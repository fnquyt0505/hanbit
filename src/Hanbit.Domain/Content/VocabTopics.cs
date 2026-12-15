using System.Text.Json.Serialization;

namespace Hanbit.Domain.Content;

/// <summary>
/// Một chủ đề từ vựng để ôn bằng trò chơi (content/topics/{slug}.json).
/// Dữ liệu do người dùng tự soạn (từ + nghĩa tiếng Việt) — coi như đã duyệt, không lấy từ 한국어기초사전.
/// </summary>
/// <param name="Order">Thứ tự hiển thị (1, 2, …).</param>
/// <param name="TitleKo">Tên chủ đề tiếng Hàn, VD <c>학용품 · 소지품</c>.</param>
public sealed record VocabTopic(
    string Slug,
    int Order,
    string TitleVi,
    string TitleKo,
    IReadOnlyList<TopicWord> Words);

/// <summary>Một từ / mẫu câu trong chủ đề.</summary>
/// <param name="Id">Id ổn định, VD <c>t01-05</c>.</param>
/// <param name="Ko">Dạng hiển thị, VD <c>밑 / 아래</c>, <c>이 + N</c>.</param>
/// <param name="Vi">Nghĩa tiếng Việt (câu hỏi của trò Viết).</param>
/// <param name="Lessons">Số bài trong giáo trình người dùng đang học.</param>
/// <param name="Answers">Đáp án chấp nhận khi gõ (đáp án đầu là dạng chuẩn); bỏ trống → <see cref="Ko"/>.</param>
/// <param name="Note">Ghi chú hiện sau khi trả lời / mặt sau flashcard, VD cách chia.</param>
/// <param name="Extra">Từ lấy từ phần ngữ pháp/ví dụ/bài tập (đánh dấu * trong file gốc).</param>
public sealed record TopicWord(
    string Id,
    string Ko,
    string Vi,
    IReadOnlyList<int> Lessons,
    IReadOnlyList<string>? Answers = null,
    string? Note = null,
    bool Extra = false)
{
    /// <summary>Đáp án chấp nhận — phần tử đầu là dạng chuẩn dùng cho trò Xếp chữ và để phát âm.</summary>
    [JsonIgnore]
    public IReadOnlyList<string> AcceptedAnswers => Answers is { Count: > 0 } ? Answers : [Ko];

    /// <summary>Dạng chuẩn để đọc/xếp chữ.</summary>
    [JsonIgnore]
    public string Primary => AcceptedAnswers[0];
}
