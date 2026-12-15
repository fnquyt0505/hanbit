using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;

namespace Hanbit.Web.Models.Vocab;

/// <summary>Thẻ chủ đề trên trang <c>/tu-vung</c>.</summary>
public sealed record TopicCardViewModel(string Slug, int Order, string TitleVi, string TitleKo, int WordCount)
{
    public static TopicCardViewModel From(VocabTopic topic) =>
        new(topic.Slug, topic.Order, topic.TitleVi, topic.TitleKo, topic.Words.Count);
}

/// <summary>Một dòng trong danh sách từ của chủ đề.</summary>
/// <param name="Speak">Chữ được đọc khi bấm nghe (dạng chuẩn, VD <c>밑</c> của <c>밑 / 아래</c>).</param>
/// <param name="LessonsLabel">VD "Bài 2" / "Bài 3, 6".</param>
public sealed record TopicWordViewModel(string Id, string Ko, string Vi, string Speak, string Romanization, string? Note, string LessonsLabel, bool Extra)
{
    public static TopicWordViewModel From(TopicWord word) => new(
        word.Id,
        word.Ko,
        word.Vi,
        word.Primary,
        RomanizationService.Romanize(word.Primary),
        word.Note,
        "Bài " + string.Join(", ", word.Lessons),
        word.Extra);
}

/// <summary>Một trò chơi ôn từ — thứ tự theo độ khó tăng dần.</summary>
/// <param name="Key">Key thành tích (T12.5): <c>flashcard</c> · <c>match</c> · <c>build</c> · <c>write</c> — xem GameScoring.Key.</param>
/// <param name="Available">Đã làm xong → hiện nút chơi; chưa → "Sắp có".</param>
public sealed record VocabGame(string Slug, string Key, string Title, string Description, bool Available)
{
    public static IReadOnlyList<VocabGame> All { get; } =
    [
        new("flashcard", "flashcard", "Flashcard", "Lật thẻ để ôn qua một lượt: tiếng Hàn ↔ nghĩa.", true),
        new("ghep-cap", "match", "Ghép cặp tính giờ", "Ghép từ tiếng Hàn với nghĩa càng nhanh càng tốt.", true),
        new("xep-chu", "build", "Nghe và xếp chữ", "Nghe từ, xếp các khối chữ thành từ đúng.", true),
        new("viet", "write", "Viết tiếng Hàn", "Đọc nghĩa, gõ lại từ bằng chữ Hàn.", true),
        new("phat-am", "speak", "Phát âm", "Đọc to từ tiếng Hàn, máy chấm điểm phát âm (đạt từ 70%).", true),
    ];
}

/// <summary>Trang <c>/tu-vung/{slug}</c>: danh sách từ + các trò chơi.</summary>
public sealed record TopicPageViewModel(TopicCardViewModel Topic, IReadOnlyList<TopicWordViewModel> Words, IReadOnlyList<VocabGame> Games)
{
    public static TopicPageViewModel From(VocabTopic topic) =>
        new(TopicCardViewModel.From(topic), topic.Words.Select(TopicWordViewModel.From).ToList(), VocabGame.All);
}

/// <summary>Trang <c>/tu-vung/{slug}/flashcard</c>.</summary>
/// <param name="CardsJson">Danh sách thẻ cho <c>vocab-flashcard.js</c> (System.Text.Json mã hóa &lt; &gt; &amp; → an toàn trong &lt;script&gt;).</param>
public sealed record FlashcardPageViewModel(TopicCardViewModel Topic, int CardCount, string CardsJson)
{
    /// <summary>Giữ nguyên chữ Hàn/Việt; vẫn mã hóa &lt; &gt; &amp; ' → an toàn trong &lt;script&gt;.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public static FlashcardPageViewModel From(VocabTopic topic)
    {
        var cards = topic.Words.Select(TopicWordViewModel.From)
            .Select(w => new { w.Id, w.Ko, w.Vi, w.Speak, w.Romanization, w.Note })
            .ToList();
        return new(TopicCardViewModel.From(topic), cards.Count, JsonSerializer.Serialize(cards, JsonOptions));
    }
}
