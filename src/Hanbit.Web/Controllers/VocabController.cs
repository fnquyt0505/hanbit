using Hanbit.Application.Abstractions;
using Hanbit.Web.Models.Vocab;

using Microsoft.AspNetCore.Mvc;

namespace Hanbit.Web.Controllers;

/// <summary>Ôn từ vựng theo chủ đề bằng trò chơi: <c>/tu-vung</c>.</summary>
[Route("tu-vung")]
public sealed class VocabController(IContentRepository contentRepository) : Controller
{
    /// <summary>Danh sách chủ đề.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var topics = await contentRepository.GetVocabTopicsAsync(cancellationToken);
        return View(topics.Select(TopicCardViewModel.From).ToList());
    }

    /// <summary>Một chủ đề: danh sách từ + các trò chơi. Không có → 404.</summary>
    [HttpGet("{slug}")]
    public async Task<IActionResult> Topic(string slug, CancellationToken cancellationToken)
    {
        var topic = await contentRepository.GetVocabTopicAsync(slug, cancellationToken);
        return topic is null ? NotFound() : View(TopicPageViewModel.From(topic));
    }

    /// <summary>Trò 1 — Flashcard.</summary>
    [HttpGet("{slug}/flashcard")]
    public async Task<IActionResult> Flashcard(string slug, CancellationToken cancellationToken)
    {
        var topic = await contentRepository.GetVocabTopicAsync(slug, cancellationToken);
        return topic is null ? NotFound() : View(FlashcardPageViewModel.From(topic));
    }

    /// <summary>Trò 2 — Ghép cặp tính giờ (màn chơi lấy qua <c>GET /api/vocab/{slug}/match</c>).</summary>
    [HttpGet("{slug}/ghep-cap")]
    public async Task<IActionResult> Match(string slug, CancellationToken cancellationToken)
    {
        var topic = await contentRepository.GetVocabTopicAsync(slug, cancellationToken);
        return topic is null ? NotFound() : View(TopicCardViewModel.From(topic));
    }

    /// <summary>Trò 4 — Viết tiếng Hàn (câu hỏi lấy qua <c>GET /api/vocab/{slug}/write</c>).</summary>
    [HttpGet("{slug}/viet")]
    public async Task<IActionResult> Write(string slug, CancellationToken cancellationToken)
    {
        var topic = await contentRepository.GetVocabTopicAsync(slug, cancellationToken);
        return topic is null ? NotFound() : View(TopicCardViewModel.From(topic));
    }

    /// <summary>Trò 3 — Nghe và xếp chữ (câu hỏi lấy qua <c>GET /api/vocab/{slug}/build</c>).</summary>
    [HttpGet("{slug}/xep-chu")]
    public async Task<IActionResult> Build(string slug, CancellationToken cancellationToken)
    {
        var topic = await contentRepository.GetVocabTopicAsync(slug, cancellationToken);
        return topic is null ? NotFound() : View(TopicCardViewModel.From(topic));
    }

    /// <summary>Trò 5 — Phát âm (từ lấy qua <c>GET /api/vocab/{slug}/speak</c>, chấm qua <c>POST /api/vocab/pronounce</c>).</summary>
    [HttpGet("{slug}/phat-am")]
    public async Task<IActionResult> Speak(string slug, CancellationToken cancellationToken)
    {
        var topic = await contentRepository.GetVocabTopicAsync(slug, cancellationToken);
        return topic is null ? NotFound() : View(TopicCardViewModel.From(topic));
    }
}
