using System.Text;

using Hanbit.Domain.Content;

namespace Hanbit.Domain.Vocab;

/// <summary>Một màn ghép cặp: các từ (cột tiếng Hàn) và nghĩa (cột tiếng Việt) — hai cột trộn thứ tự độc lập.</summary>
public sealed record MatchBoard(IReadOnlyList<TopicWord> Words, IReadOnlyList<string> Meanings);

/// <summary>
/// Trò 2 — Ghép cặp tính giờ (T12.2). Một lượt ≤ <see cref="MaxBoards"/> màn, mỗi màn ≤ <see cref="MaxPairsPerBoard"/> cặp.
/// Trong một màn không có 2 từ cùng chữ Hàn (VD 분 "vị" và 분 "phút") để người chơi không phải đoán.
/// </summary>
public static class MatchGame
{
    public const int MaxPairsPerBoard = 5;
    public const int MaxBoards = 2;

    /// <summary>Giây cộng thêm cho mỗi lần ghép sai.</summary>
    public const int PenaltySeconds = 3;

    /// <summary>
    /// Sinh các màn của một lượt (cùng <paramref name="seed"/> → cùng kết quả). Chủ đề ≤ 5 từ → 1 màn;
    /// nhiều hơn → 2 màn chia đều (VD 9 từ → 5 + 4), lấy ngẫu nhiên tối đa 10 từ.
    /// </summary>
    public static IReadOnlyList<MatchBoard> CreateBoards(VocabTopic topic, int seed)
    {
        ArgumentNullException.ThrowIfNull(topic);
        var random = new Random(seed);
        var pool = Shuffle(topic.Words, random);
        var total = Math.Min(pool.Count, MaxPairsPerBoard * MaxBoards);
        var boardCount = total <= MaxPairsPerBoard ? 1 : MaxBoards;
        var sizes = Enumerable.Range(0, boardCount)
            .Select(i => (total / boardCount) + (i < total % boardCount ? 1 : 0))
            .ToList();

        var boards = new List<MatchBoard>();
        foreach (var size in sizes)
        {
            var words = TakeDistinctKo(pool, size);
            if (words.Count == 0)
            {
                break;
            }

            boards.Add(new MatchBoard(words, Shuffle(words.Select(w => w.Vi).ToList(), random)));
        }

        return boards;
    }

    /// <summary>Nghĩa <paramref name="meaning"/> có đúng là nghĩa của <paramref name="word"/> không (so NFC, bỏ khoảng trắng hai đầu).</summary>
    public static bool IsMatch(TopicWord word, string? meaning)
    {
        ArgumentNullException.ThrowIfNull(word);
        return meaning is not null
            && string.Equals(Normalize(word.Vi), Normalize(meaning), StringComparison.Ordinal);
    }

    private static string Normalize(string value) => value.Normalize(NormalizationForm.FormC).Trim();

    /// <summary>Lấy lần lượt từ đầu <paramref name="pool"/> (và xóa khỏi pool) các từ có chữ Hàn chưa có trong màn.</summary>
    private static List<TopicWord> TakeDistinctKo(List<TopicWord> pool, int size)
    {
        var picked = new List<TopicWord>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < pool.Count && picked.Count < size;)
        {
            if (seen.Add(pool[i].Ko))
            {
                picked.Add(pool[i]);
                pool.RemoveAt(i);
            }
            else
            {
                i++;
            }
        }

        return picked;
    }

    private static List<T> Shuffle<T>(IEnumerable<T> items, Random random)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
