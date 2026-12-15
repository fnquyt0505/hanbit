using System.Text.Json.Serialization;

using Hanbit.Application.Abstractions;
using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;
using Hanbit.Domain.Progress;
using Hanbit.Domain.Vocab;

using Microsoft.AspNetCore.Mvc;

namespace Hanbit.Web.Controllers.Api;

/// <summary>
/// API stateless cho trò chơi ôn từ theo chủ đề (giai đoạn 12): server sinh lượt chơi + chấm, trình duyệt hiển thị.
/// Lượt chơi KHÔNG chứa đáp án (nghĩa không gắn với từ) — chấm từng câu qua <c>POST /api/vocab/check</c>.
/// </summary>
[ApiController]
[Route("api/vocab")]
public sealed class VocabApiController(IContentRepository contentRepository, IClock clock) : ControllerBase
{
    /// <summary>Kiểu câu trả lời: chọn nghĩa tiếng Việt cho từ (ghép cặp).</summary>
    public const string MeaningKind = "meaning";

    /// <summary>Kiểu câu trả lời: các khối xếp liền nhau (xếp chữ).</summary>
    public const string BuildKind = "build";

    /// <summary>Kiểu câu trả lời: gõ từ bằng chữ Hàn (viết).</summary>
    public const string WriteKind = "write";

    /// <summary>
    /// Ghép cặp: <c>GET /api/vocab/{topic}/match?seed=</c> → các màn (cột từ + cột nghĩa trộn riêng). Chủ đề không có → 404.
    /// </summary>
    [HttpGet("{topic}/match")]
    [ProducesResponseType<MatchResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MatchResponse>> Match(string topic, [FromQuery] int? seed, CancellationToken cancellationToken)
    {
        var model = await contentRepository.GetVocabTopicAsync(topic, cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        var boards = MatchGame.CreateBoards(model, seed ?? Random.Shared.Next());
        return new MatchResponse(
            model.Slug,
            MatchGame.PenaltySeconds,
            boards.Select(b => new MatchBoardDto(
                b.Words.Select(w => new MatchWordDto(w.Id, w.Ko, w.Primary)).ToList(),
                b.Meanings)).ToList());
    }

    /// <summary>
    /// Xếp chữ: <c>GET /api/vocab/{topic}/build?seed=</c> → tối đa 10 câu (nghĩa, chữ đọc, khối đã trộn + khối gây nhiễu,
    /// số ô theo cụm). Chủ đề không có → 404.
    /// </summary>
    [HttpGet("{topic}/build")]
    [ProducesResponseType<BuildResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BuildResponse>> Build(string topic, [FromQuery] int? seed, CancellationToken cancellationToken)
    {
        var model = await contentRepository.GetVocabTopicAsync(topic, cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        var puzzles = BuildGame.CreateRound(model, seed ?? Random.Shared.Next());
        return new BuildResponse(model.Slug, puzzles
            .Select(p => new BuildPuzzleDto(
                p.Word.Id,
                p.Word.Vi,
                p.Word.Primary,
                p.Mode == BuildMode.Syllable ? "syllable" : "jamo",
                p.Blocks,
                p.SlotGroups))
            .ToList());
    }

    /// <summary>
    /// Chấm một câu: <c>{ topic, wordId, kind, answer }</c> → đúng/sai. Với <c>meaning</c> (ghép cặp) không trả đáp án
    /// để người chơi thử lại. Chủ đề/từ/kiểu không hợp lệ → 400.
    /// </summary>
    [HttpPost("check")]
    [ProducesResponseType<VocabCheckResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<VocabCheckResponse>> Check(VocabCheckRequest request, CancellationToken cancellationToken)
    {
        var word = await FindWordAsync(request.Topic, request.WordId, cancellationToken);
        if (word is null)
        {
            ModelState.AddModelError(nameof(request.WordId), "Không có từ này trong chủ đề.");
            return ValidationProblem(ModelState);
        }

        if (request.Answer is null || request.Answer.Length > VocabCheckRequest.MaxAnswerLength)
        {
            ModelState.AddModelError(nameof(request.Answer), $"Câu trả lời bắt buộc, tối đa {VocabCheckRequest.MaxAnswerLength} ký tự.");
            return ValidationProblem(ModelState);
        }

        if (request.Kind == MeaningKind)
        {
            return new VocabCheckResponse(MatchGame.IsMatch(word, request.Answer));
        }

        if (request.Kind == BuildKind)
        {
            return Reveal(BuildGame.IsCorrect(word, request.Answer), word);
        }

        if (request.Kind == WriteKind)
        {
            var correct = WriteGame.IsCorrect(word, request.Answer);
            return Reveal(correct, word) with { Hints = correct ? null : WriteGame.Explain(word, request.Answer) };
        }

        ModelState.AddModelError(nameof(request.Kind), $"Kiểu câu trả lời '{request.Kind}' không hợp lệ.");
        return ValidationProblem(ModelState);
    }

    /// <summary>
    /// Viết: <c>GET /api/vocab/{topic}/write?seed=</c> → tối đa 10 câu, mỗi câu chỉ có id + nghĩa. Chủ đề không có → 404.
    /// </summary>
    [HttpGet("{topic}/write")]
    [ProducesResponseType<WriteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WriteResponse>> Write(string topic, [FromQuery] int? seed, CancellationToken cancellationToken)
    {
        var model = await contentRepository.GetVocabTopicAsync(topic, cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        var words = WriteGame.CreateRound(model, seed ?? Random.Shared.Next());
        return new WriteResponse(model.Slug, words.Select(w => new WriteQuestionDto(w.Id, w.Vi)).ToList());
    }

    /// <summary>
    /// Phát âm: <c>GET /api/vocab/{topic}/speak?seed=</c> → tối đa 10 từ để đọc to (chữ Hàn, phiên âm, nghĩa — người chơi cần thấy
    /// từ để đọc). Chủ đề không có → 404.
    /// </summary>
    [HttpGet("{topic}/speak")]
    [ProducesResponseType<SpeakResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SpeakResponse>> Speak(string topic, [FromQuery] int? seed, CancellationToken cancellationToken)
    {
        var model = await contentRepository.GetVocabTopicAsync(topic, cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        var words = SpeakGame.CreateRound(model, seed ?? Random.Shared.Next());
        return new SpeakResponse(model.Slug, words
            .Select(w => new SpeakQuestionDto(w.Id, w.Primary, w.Vi, RomanizationService.Romanize(w.Primary)))
            .ToList());
    }

    /// <summary>
    /// Chấm phát âm: <c>{ topic, wordId, transcripts[] }</c> (các câu trình duyệt nhận dạng được, tối đa 5) → phần trăm khớp,
    /// đạt/chưa đạt (mốc 70%), câu nghe được, nhận xét, chỗ khác. Server không nhận/lưu âm thanh. Không hợp lệ → 400.
    /// </summary>
    [HttpPost("pronounce")]
    [ProducesResponseType<SpeakAssessment>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SpeakAssessment>> Pronounce(PronounceRequest request, CancellationToken cancellationToken)
    {
        var word = await FindWordAsync(request.Topic, request.WordId, cancellationToken);
        if (word is null)
        {
            ModelState.AddModelError(nameof(request.WordId), "Không có từ này trong chủ đề.");
            return ValidationProblem(ModelState);
        }

        if (request.Transcripts is null || request.Transcripts.Count > SpeakGame.MaxTranscripts
            || request.Transcripts.Any(t => t is null || t.Length > SpeakGame.MaxTranscriptLength))
        {
            ModelState.AddModelError(
                nameof(request.Transcripts),
                $"Cần danh sách tối đa {SpeakGame.MaxTranscripts} câu nghe được, mỗi câu tối đa {SpeakGame.MaxTranscriptLength} ký tự.");
            return ValidationProblem(ModelState);
        }

        return SpeakGame.Assess(word, request.Transcripts);
    }

    /// <summary>Gợi ý trò Viết: <c>GET /api/vocab/{topic}/hint/{wordId}</c> → âm tiết đầu + số âm tiết. Không có → 404.</summary>
    [HttpGet("{topic}/hint/{wordId}")]
    [ProducesResponseType<WriteHint>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WriteHint>> Hint(string topic, string wordId, CancellationToken cancellationToken)
    {
        var word = await FindWordAsync(topic, wordId, cancellationToken);
        return word is null ? NotFound() : WriteGame.Hint(word);
    }

    /// <summary>
    /// Kết thúc lượt chơi (T12.5): <c>{ topic, game, correct, total, hinted, mistakes, timeMs, previous }</c> → sao + thành tích
    /// mới để trình duyệt lưu vào <c>games["{topic}/{game}"]</c>. Server không lưu gì. Flashcard chỉ tính lượt đủ mọi thẻ;
    /// ghép cặp bắt buộc có <c>timeMs</c>. Dữ liệu không hợp lệ → 400.
    /// </summary>
    [HttpPost("result")]
    [ProducesResponseType<VocabResultResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<VocabResultResponse>> Result(VocabResultRequest request, CancellationToken cancellationToken)
    {
        var model = request.Topic is null ? null : await contentRepository.GetVocabTopicAsync(request.Topic, cancellationToken);
        if (model is null)
        {
            ModelState.AddModelError(nameof(request.Topic), "Không có chủ đề này.");
            return ValidationProblem(ModelState);
        }

        if (!GameScoring.TryParse(request.Game, out var game))
        {
            ModelState.AddModelError(nameof(request.Game), "Trò chơi phải là flashcard, match, build, write hoặc speak.");
            return ValidationProblem(ModelState);
        }

        var words = model.Words.Count;
        if (request.Total < 1 || request.Total > words || (game == VocabGameKind.Flashcard && request.Total != words))
        {
            ModelState.AddModelError(nameof(request.Total), "Số câu của lượt không khớp với chủ đề.");
        }

        if (request.Correct < 0 || request.Correct > request.Total
            || request.Hinted < 0 || request.Hinted > request.Total - request.Correct
            || request.Mistakes < 0 || request.Mistakes > VocabResultRequest.MaxMistakes)
        {
            ModelState.AddModelError(nameof(request.Correct), "Số câu đúng / gợi ý / lần sai không hợp lệ.");
        }

        if (game == VocabGameKind.Match && request.TimeMs is not (> 0 and <= GameScoring.MaxTimeMs))
        {
            ModelState.AddModelError(nameof(request.TimeMs), "Trò ghép cặp cần thời gian (1 ms – 60 phút).");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var outcome = GameScoring.Score(
            game,
            new GameRun(request.Correct, request.Total, request.Hinted, request.Mistakes, request.TimeMs),
            request.Previous,
            clock.UtcNow);
        return new VocabResultResponse(
            LearnerProgress.GameKey(model.Slug, GameScoring.Key(game)),
            outcome.Record,
            outcome.Stars,
            outcome.NewBestStars,
            outcome.NewBestTime);
    }

    /// <summary>Kết quả kèm đáp án chuẩn (trò xếp chữ / viết: người chơi đã trả lời, xem lại để học).</summary>
    private static VocabCheckResponse Reveal(bool correct, TopicWord word) =>
        new(correct, word.Ko, RomanizationService.Romanize(word.Primary), word.Note);

    private async Task<TopicWord?> FindWordAsync(string? topic, string? wordId, CancellationToken cancellationToken)
    {
        if (topic is null || wordId is null)
        {
            return null;
        }

        var model = await contentRepository.GetVocabTopicAsync(topic, cancellationToken);
        return model?.Words.FirstOrDefault(w => w.Id == wordId);
    }
}

/// <param name="Speak">Chữ được đọc khi chọn từ.</param>
public sealed record MatchWordDto(string Id, string Ko, string Speak);

public sealed record MatchBoardDto(IReadOnlyList<MatchWordDto> Words, IReadOnlyList<string> Meanings);

public sealed record MatchResponse(string Topic, int PenaltySeconds, IReadOnlyList<MatchBoardDto> Boards);

/// <param name="Kind"><c>meaning</c> (ghép cặp) · <c>build</c> (xếp chữ) · <c>write</c> (viết).</param>
public sealed record VocabCheckRequest(string? Topic, string? WordId, string? Kind, string? Answer)
{
    public const int MaxAnswerLength = 200;
}

/// <param name="Expected">Đáp án chuẩn (chỉ trả với xếp chữ / viết).</param>
/// <param name="Hints">Viết sai: chỗ khác theo từng âm tiết, VD "Âm tiết 2: 선 → 산 (nguyên âm ㅓ → ㅏ)".</param>
public sealed record VocabCheckResponse(
    bool Correct,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Expected = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Romanization = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Hints = null);

/// <param name="Vi">Nghĩa (câu hỏi).</param>
/// <param name="Speak">Chữ được đọc.</param>
/// <param name="Mode"><c>syllable</c> | <c>jamo</c>.</param>
public sealed record BuildPuzzleDto(string Id, string Vi, string Speak, string Mode, IReadOnlyList<string> Blocks, IReadOnlyList<int> SlotGroups);

public sealed record BuildResponse(string Topic, IReadOnlyList<BuildPuzzleDto> Puzzles);

public sealed record WriteQuestionDto(string Id, string Vi);

public sealed record WriteResponse(string Topic, IReadOnlyList<WriteQuestionDto> Questions);

/// <param name="Game"><c>flashcard</c> · <c>match</c> · <c>build</c> · <c>write</c>.</param>
/// <param name="Previous">Thành tích cũ trên thiết bị (<c>games["{topic}/{game}"]</c>), null = chưa chơi.</param>
public sealed record VocabResultRequest(
    string? Topic,
    string? Game,
    int Correct,
    int Total,
    int Hinted = 0,
    int Mistakes = 0,
    int? TimeMs = null,
    GameRecord? Previous = null)
{
    public const int MaxMistakes = 10_000;
}

/// <param name="Key">Key để lưu thành tích, VD <c>mon-an/match</c>.</param>
/// <param name="Stars">Sao của lượt này.</param>
public sealed record VocabResultResponse(string Key, GameRecord Record, int Stars, bool NewBestStars, bool NewBestTime);

/// <param name="Ko">Từ cần đọc (dạng chuẩn).</param>
public sealed record SpeakQuestionDto(string Id, string Ko, string Vi, string Romanization);

public sealed record SpeakResponse(string Topic, IReadOnlyList<SpeakQuestionDto> Questions);

/// <param name="Transcripts">Các khả năng máy nhận dạng giọng nói trả về (tốt nhất trước).</param>
public sealed record PronounceRequest(string? Topic, string? WordId, IReadOnlyList<string?>? Transcripts);
