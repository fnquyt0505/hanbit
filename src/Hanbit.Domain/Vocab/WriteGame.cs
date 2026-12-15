using System.Globalization;
using System.Text;

using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;

namespace Hanbit.Domain.Vocab;

/// <summary>Gợi ý của trò Viết: âm tiết đầu + số âm tiết của dạng chuẩn.</summary>
public sealed record WriteHint(string First, int Syllables);

/// <summary>
/// Trò 4 — Viết tiếng Hàn (T12.4): đọc nghĩa, gõ từ bằng chữ Hàn. Chấm bỏ qua dấu cách, dấu câu, hoa/thường;
/// chấp nhận mọi đáp án trong <see cref="TopicWord.AcceptedAnswers"/>. Sai → chỉ ra chỗ khác theo từng âm tiết
/// (phụ âm đầu / nguyên âm / patchim) so với đáp án gần nhất.
/// </summary>
public static class WriteGame
{
    public const int MaxQuestions = 10;

    /// <summary>Tối đa số dòng giải thích chỗ sai.</summary>
    public const int MaxExplanations = 3;

    /// <summary>Một lượt: tối đa <see cref="MaxQuestions"/> từ ngẫu nhiên (cùng seed → cùng kết quả).</summary>
    public static IReadOnlyList<TopicWord> CreateRound(VocabTopic topic, int seed)
    {
        ArgumentNullException.ThrowIfNull(topic);
        return Shuffler.Shuffle(topic.Words, new Random(seed)).Take(MaxQuestions).ToList();
    }

    /// <summary>NFC → chỉ giữ chữ và số (bỏ dấu cách, dấu câu, ký hiệu) → chữ thường.</summary>
    public static string Compact(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormC))
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLower(c, CultureInfo.InvariantCulture));
            }
        }

        return builder.ToString();
    }

    public static bool IsCorrect(TopicWord word, string? answer)
    {
        ArgumentNullException.ThrowIfNull(word);
        var compact = Compact(answer);
        return compact.Length > 0 && word.AcceptedAnswers.Any(a => Compact(a) == compact);
    }

    /// <summary>Âm tiết đầu và số âm tiết của dạng chuẩn.</summary>
    public static WriteHint Hint(TopicWord word)
    {
        ArgumentNullException.ThrowIfNull(word);
        var syllables = word.Primary.Where(HangulSyllable.IsSyllable).ToList();
        return new WriteHint(syllables.Count > 0 ? syllables[0].ToString() : string.Empty, syllables.Count);
    }

    /// <summary>
    /// Giải thích chỗ sai (tiếng Việt) so với đáp án gần nhất. Đúng hoặc bỏ trống → rỗng.
    /// VD gõ <c>우선</c>, đáp án <c>우산</c> → "Âm tiết 2: nguyên âm ㅓ → ㅏ".
    /// </summary>
    public static IReadOnlyList<string> Explain(TopicWord word, string? answer)
    {
        ArgumentNullException.ThrowIfNull(word);
        var actual = Compact(answer);
        if (actual.Length == 0 || IsCorrect(word, answer))
        {
            return [];
        }

        var expected = Closest(word, actual);
        if (actual.Any(IsLatin) && !expected.Any(IsLatin))
        {
            return ["Hãy gõ bằng chữ Hàn (bật bàn phím tiếng Hàn)."];
        }

        if (actual.Length != expected.Length)
        {
            return [$"Đáp án có {expected.Length} âm tiết, bạn gõ {actual.Length}."];
        }

        var explanations = new List<string>();
        for (var i = 0; i < expected.Length && explanations.Count < MaxExplanations; i++)
        {
            if (actual[i] != expected[i])
            {
                explanations.Add($"Âm tiết {i + 1}: {DescribeDifference(actual[i], expected[i])}");
            }
        }

        return explanations;
    }

    /// <summary>Đáp án chấp nhận (dạng gọn) cùng độ dài với câu trả lời nếu có, ngược lại dạng chuẩn.</summary>
    private static string Closest(TopicWord word, string actual)
    {
        var candidates = word.AcceptedAnswers.Select(Compact).ToList();
        return candidates
            .Where(c => c.Length == actual.Length)
            .OrderBy(c => Enumerable.Range(0, c.Length).Count(i => c[i] != actual[i]))
            .FirstOrDefault() ?? candidates[0];
    }

    internal static string DescribeDifference(char actual, char expected)
    {
        if (!HangulSyllable.IsSyllable(actual) || !HangulSyllable.IsSyllable(expected))
        {
            return $"{actual} → {expected}";
        }

        var a = HangulSyllable.Decompose(actual);
        var e = HangulSyllable.Decompose(expected);
        var parts = new List<string>();
        if (a.Initial != e.Initial)
        {
            parts.Add($"phụ âm đầu {a.InitialJamo} → {e.InitialJamo}");
        }

        if (a.Medial != e.Medial)
        {
            parts.Add($"nguyên âm {a.MedialJamo} → {e.MedialJamo}");
        }

        if (a.Final != e.Final)
        {
            parts.Add((a.Final, e.Final) switch
            {
                (0, _) => $"thiếu patchim {e.FinalJamo}",
                (_, 0) => $"thừa patchim {a.FinalJamo}",
                _ => $"patchim {a.FinalJamo} → {e.FinalJamo}",
            });
        }

        return $"{actual} → {expected} ({string.Join(", ", parts)})";
    }

    private static bool IsLatin(char c) => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');
}
