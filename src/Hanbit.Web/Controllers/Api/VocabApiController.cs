using Hanbit.Application.Abstractions;
using Hanbit.Domain.Content;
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

        ModelState.AddModelError(nameof(request.Kind), $"Kiểu câu trả lời '{request.Kind}' không hợp lệ.");
        return ValidationProblem(ModelState);
    }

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

/// <param name="Kind"><c>meaning</c> (ghép cặp).</param>
public sealed record VocabCheckRequest(string? Topic, string? WordId, string? Kind, string? Answer)
{
    public const int MaxAnswerLength = 200;
}

public sealed record VocabCheckResponse(bool Correct);
