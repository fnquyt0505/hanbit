using System.Text.Json.Serialization;

using Hanbit.Application.Abstractions;
using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;
using Hanbit.Domain.Vocab;

using Microsoft.AspNetCore.Mvc;

namespace Hanbit.Web.Controllers.Api;

/// <summary>
/// API stateless cho trò chơi ôn từ theo chủ đề (giai đoạn 12): server sinh lượt chơi + chấm, trình duyệt hiển thị.
/// Lượt chơi KHÔNG chứa đáp án (nghĩa không gắn với từ) — chấm từng câu qua <c>POST /api/vocab/check</c>.
/// </summary>
[ApiController]
[Route("api/vocab")]
public sealed class VocabApiController(IContentRepository contentRepository) : ControllerBase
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

    /// <summary>Gợi ý trò Viết: <c>GET /api/vocab/{topic}/hint/{wordId}</c> → âm tiết đầu + số âm tiết. Không có → 404.</summary>
    [HttpGet("{topic}/hint/{wordId}")]
    [ProducesResponseType<WriteHint>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WriteHint>> Hint(string topic, string wordId, CancellationToken cancellationToken)
    {
        var word = await FindWordAsync(topic, wordId, cancellationToken);
        return word is null ? NotFound() : WriteGame.Hint(word);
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
