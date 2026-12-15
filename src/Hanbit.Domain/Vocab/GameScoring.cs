using Hanbit.Domain.Progress;

namespace Hanbit.Domain.Vocab;

/// <summary>Các trò ôn từ theo chủ đề — <see cref="GameScoring.Key"/> là phần sau dấu "/" trong key thành tích.</summary>
public enum VocabGameKind
{
    Flashcard,
    Match,
    Build,
    Write,
    Speak,
}

/// <summary>Kết quả một lượt chơi do trình duyệt báo (không chống gian lận — MVP không có bảng xếp hạng).</summary>
/// <param name="Correct">Số câu đúng ngay lần đầu, không dùng gợi ý (flashcard: số thẻ nhớ ngay).</param>
/// <param name="Total">Số câu/thẻ/cặp của lượt.</param>
/// <param name="Hinted">Trò viết: số câu đúng nhờ gợi ý · trò phát âm: số từ chỉ đạt sau khi nói lại.</param>
/// <param name="Mistakes">Trò ghép cặp: số lần ghép sai.</param>
/// <param name="TimeMs">Trò ghép cặp: tổng thời gian (ms, đã cộng giây phạt).</param>
public sealed record GameRun(int Correct, int Total, int Hinted = 0, int Mistakes = 0, int? TimeMs = null);

/// <param name="Stars">Sao của lượt này (1–3).</param>
/// <param name="Record">Thành tích sau khi gộp lượt này.</param>
/// <param name="NewBestStars">Lượt này nhiều sao hơn trước (lượt đầu tiên cũng tính).</param>
/// <param name="NewBestTime">Trò ghép cặp: lượt này nhanh hơn kỷ lục cũ (lượt đầu tiên cũng tính).</param>
public sealed record GameOutcome(int Stars, GameRecord Record, bool NewBestStars, bool NewBestTime);

/// <summary>
/// Tính sao cho trò ôn từ (T12.5). Hoàn thành lượt luôn được ít nhất 1 sao.
/// <list type="bullet">
/// <item>Flashcard / xếp chữ / viết: theo tỉ lệ đúng ngay lần đầu — ≥ 90% → 3 sao, ≥ 60% → 2 sao. Trò viết: câu đúng nhờ gợi ý tính nửa câu; trò phát âm: từ đạt sau khi nói lại tính nửa.</item>
/// <item>Ghép cặp: theo số lần sai — 0 → 3 sao, ≤ 3 → 2 sao; thời gian chỉ dùng làm kỷ lục.</item>
/// </list>
/// </summary>
public static class GameScoring
{
    public const int MaxStars = 3;
    public const double ThreeStarRatio = 0.9;
    public const double TwoStarRatio = 0.6;
    public const int TwoStarMaxMistakes = 3;
    public const int MaxTimeMs = 60 * 60 * 1000;
    public const int MaxPlays = 100_000;

    public static IReadOnlyList<VocabGameKind> All { get; } = Enum.GetValues<VocabGameKind>();

    /// <summary>Phần trò chơi trong key thành tích: <c>flashcard</c> · <c>match</c> · <c>build</c> · <c>write</c> · <c>speak</c>.</summary>
    public static string Key(VocabGameKind game) => game.ToString().ToLowerInvariant();

    public static bool TryParse(string? key, out VocabGameKind game)
    {
        foreach (var candidate in All)
        {
            if (string.Equals(Key(candidate), key, StringComparison.Ordinal))
            {
                game = candidate;
                return true;
            }
        }

        game = default;
        return false;
    }

    /// <summary>Sao theo tỉ lệ đúng (điểm / tổng).</summary>
    public static int StarsForAccuracy(double points, int total)
    {
        if (total <= 0)
        {
            return 1;
        }

        var ratio = points / total;
        return ratio >= ThreeStarRatio ? 3 : ratio >= TwoStarRatio ? 2 : 1;
    }

    /// <summary>Sao trò ghép cặp theo số lần sai.</summary>
    public static int StarsForMatch(int mistakes) => mistakes <= 0 ? 3 : mistakes <= TwoStarMaxMistakes ? 2 : 1;

    public static int Stars(VocabGameKind game, GameRun run)
    {
        var total = Math.Max(0, run.Total);
        var correct = Math.Clamp(run.Correct, 0, total);
        return game switch
        {
            VocabGameKind.Match => StarsForMatch(run.Mistakes),
            VocabGameKind.Write or VocabGameKind.Speak => StarsForAccuracy(correct + (0.5 * Math.Clamp(run.Hinted, 0, total - correct)), total),
            _ => StarsForAccuracy(correct, total),
        };
    }

    /// <summary>Chấm lượt chơi và gộp vào thành tích cũ: giữ sao cao nhất, thời gian ngắn nhất, cộng số lượt.</summary>
    /// <param name="previous">Thành tích cũ trên thiết bị (null = chưa chơi); giá trị lạ được kẹp lại.</param>
    public static GameOutcome Score(VocabGameKind game, GameRun run, GameRecord? previous, DateTimeOffset now)
    {
        var stars = Stars(game, run);
        var oldStars = previous is null ? 0 : Math.Clamp(previous.Stars, 0, MaxStars);
        int? oldTime = previous?.BestTimeMs is int best && best > 0 ? Math.Min(best, MaxTimeMs) : null;
        int? time = game == VocabGameKind.Match && run.TimeMs is int ms ? Math.Clamp(ms, 1, MaxTimeMs) : null;

        var newBestTime = time is { } current && (oldTime is null || current < oldTime);
        var record = new GameRecord(
            Math.Max(stars, oldStars),
            newBestTime ? time : oldTime,
            Math.Clamp((previous?.Plays ?? 0) + 1, 1, MaxPlays),
            now);
        return new GameOutcome(stars, record, stars > oldStars, newBestTime);
    }
}
