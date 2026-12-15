using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;

namespace Hanbit.Domain.Vocab;

/// <summary>Kết quả chấm một lần phát âm.</summary>
/// <param name="Percent">Độ khớp 0–100 giữa câu máy nghe được và đáp án (theo từng phụ âm/nguyên âm).</param>
/// <param name="Passed">Đạt (≥ <see cref="SpeakGame.PassPercent"/>%) — dưới mức này phải phát âm lại.</param>
/// <param name="Heard">Câu máy nghe được khớp nhất (rỗng = không nghe thấy gì).</param>
/// <param name="Verdict">Nhận xét chung (tiếng Việt).</param>
/// <param name="Hints">Chỗ khác theo từng âm tiết, VD "Âm tiết 2: 선 → 산 (nguyên âm ㅓ → ㅏ)".</param>
public sealed record SpeakAssessment(int Percent, bool Passed, string Heard, string Verdict, IReadOnlyList<string> Hints);

/// <summary>
/// Trò 5 — Phát âm (T12.6): đọc to từ tiếng Hàn, trình duyệt nhận dạng giọng nói (Web Speech API) rồi gửi các câu nghe được;
/// server chấm độ khớp với đáp án theo chuỗi phụ âm đầu / nguyên âm / patchim (khoảng cách Levenshtein).
/// <para>
/// Lưu ý: máy nhận dạng luôn trả chữ viết chuẩn của từ nó nghe ra, nên điểm đo "người Hàn/máy nghe ra đúng từ đến đâu",
/// không phải phân tích âm vị học. Chữ số ("6월", "1개") được đọc lại thành chữ Hàn trước khi so (<see cref="KoreanNumbers"/>).
/// </para>
/// </summary>
public static class SpeakGame
{
    public const int MaxQuestions = 10;
    public const int PassPercent = 70;

    /// <summary>Số câu nghe được tối đa được xét (máy nhận dạng trả vài khả năng).</summary>
    public const int MaxTranscripts = 5;

    public const int MaxTranscriptLength = 200;

    /// <summary>Một lượt: tối đa <see cref="MaxQuestions"/> từ ngẫu nhiên (cùng seed → cùng kết quả).</summary>
    public static IReadOnlyList<TopicWord> CreateRound(VocabTopic topic, int seed)
    {
        ArgumentNullException.ThrowIfNull(topic);
        return Shuffler.Shuffle(topic.Words, new Random(seed)).Take(MaxQuestions).ToList();
    }

    /// <summary>Chấm: lấy cặp (câu nghe được × cách đọc chữ số × đáp án chấp nhận) khớp nhất.</summary>
    public static SpeakAssessment Assess(TopicWord word, IReadOnlyList<string?>? transcripts)
    {
        ArgumentNullException.ThrowIfNull(word);
        var heardCandidates = (transcripts ?? [])
            .Take(MaxTranscripts)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t!.Length > MaxTranscriptLength ? t[..MaxTranscriptLength] : t)
            .ToList();
        if (heardCandidates.Count == 0)
        {
            return new SpeakAssessment(0, false, string.Empty, "Chưa nghe thấy gì — bấm micro rồi nói to, rõ ràng.", []);
        }

        var expectedForms = word.AcceptedAnswers.Select(WriteGame.Compact).Where(e => e.Length > 0).Distinct().ToList();
        (double Score, string Heard, string Compact, string Expected) best = (-1, string.Empty, string.Empty, expectedForms[0]);
        foreach (var heard in heardCandidates)
        {
            foreach (var reading in KoreanNumbers.Readings(heard))
            {
                var compact = WriteGame.Compact(reading);
                foreach (var expected in expectedForms)
                {
                    var score = Similarity(compact, expected);
                    if (score > best.Score)
                    {
                        best = (score, heard.Trim(), compact, expected);
                    }
                }
            }
        }

        var percent = (int)Math.Round(best.Score * 100, MidpointRounding.AwayFromZero);
        return new SpeakAssessment(percent, percent >= PassPercent, best.Heard, Verdict(percent), Explain(best.Compact, best.Expected));
    }

    /// <summary>Độ khớp 0–1 = 1 − khoảng cách Levenshtein / độ dài lớn hơn, trên chuỗi phụ âm/nguyên âm/patchim.</summary>
    public static double Similarity(string actual, string expected)
    {
        var a = Jamo(actual);
        var e = Jamo(expected);
        var longest = Math.Max(a.Count, e.Count);
        return longest == 0 ? 1 : 1 - ((double)Levenshtein(a, e) / longest);
    }

    public static string Verdict(int percent) => percent switch
    {
        >= 95 => "Xuất sắc! Phát âm rất chuẩn.",
        >= 85 => "Rất tốt — gần như chuẩn.",
        >= PassPercent => "Đạt — vẫn còn chỗ chưa rõ, nghe mẫu để chỉnh thêm.",
        >= 40 => "Chưa đạt — nghe mẫu rồi phát âm lại.",
        _ => "Máy chưa nhận ra từ này — nói chậm, rõ từng âm tiết rồi thử lại.",
    };

    /// <summary>Chỗ khác giữa câu nghe được và đáp án (dạng gọn).</summary>
    private static IReadOnlyList<string> Explain(string heard, string expected)
    {
        if (heard == expected || heard.Length == 0)
        {
            return [];
        }

        if (heard.Length != expected.Length)
        {
            return [$"Đáp án có {expected.Length} âm tiết, máy nghe được {heard.Length}."];
        }

        var hints = new List<string>();
        for (var i = 0; i < expected.Length && hints.Count < WriteGame.MaxExplanations; i++)
        {
            if (heard[i] != expected[i])
            {
                hints.Add($"Âm tiết {i + 1}: {WriteGame.DescribeDifference(heard[i], expected[i])}");
            }
        }

        return hints;
    }

    /// <summary>Âm tiết Hangul → phụ âm đầu (trừ ㅇ câm), nguyên âm, patchim; ký tự khác giữ nguyên.</summary>
    private static List<int> Jamo(string text)
    {
        var result = new List<int>(text.Length * 3);
        foreach (var c in text)
        {
            if (!HangulSyllable.IsSyllable(c))
            {
                result.Add(10_000 + c);
                continue;
            }

            var s = HangulSyllable.Decompose(c);
            if (s.Initial != HangulSyllable.SilentInitial)
            {
                result.Add(s.Initial);
            }

            result.Add(100 + s.Medial);
            if (s.Final != 0)
            {
                result.Add(200 + s.Final);
            }
        }

        return result;
    }

    private static int Levenshtein(List<int> a, List<int> b)
    {
        var previous = new int[b.Count + 1];
        var current = new int[b.Count + 1];
        for (var j = 0; j <= b.Count; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Count; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Count; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Count];
    }
}
