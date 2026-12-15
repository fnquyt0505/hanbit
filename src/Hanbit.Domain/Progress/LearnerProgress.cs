namespace Hanbit.Domain.Progress;

/// <summary>
/// Tiến độ người học chế độ khách — lưu ở localStorage (<c>hanbit.progress.v1</c>), server chỉ xử lý (ARCHITECTURE §6).
/// Đổi cấu trúc → tăng <see cref="CurrentSchemaVersion"/> + hàm migrate + test (RULES).
/// </summary>
/// <param name="Lessons">Key <c>"course/lesson"</c>.</param>
/// <param name="Cards">Thẻ ôn tập, key = id mục (VD <c>kd-123</c>).</param>
/// <param name="Activity">Hoạt động theo ngày (giờ Việt Nam), tối đa <see cref="ActivityHistoryDays"/> ngày gần nhất.</param>
/// <param name="Games">
/// Thành tích trò chơi ôn từ theo chủ đề (schema 2, T12.5), key <c>"{chủ đề}/{trò}"</c> — xem <see cref="GameKey"/>.
/// Thiếu (dữ liệu schema 1) → rỗng.
/// </param>
public sealed record LearnerProgress(
    int SchemaVersion,
    DateTimeOffset CreatedAt,
    IReadOnlyDictionary<string, LessonRecord> Lessons,
    IReadOnlyDictionary<string, ReviewCard> Cards,
    IReadOnlyList<DailyActivity> Activity,
    int TotalXp,
    IReadOnlyDictionary<string, GameRecord>? Games = null)
{
    /// <summary>Schema 2 (T12.5): thêm <see cref="Games"/>.</summary>
    public const int CurrentSchemaVersion = 2;
    public const int ActivityHistoryDays = 365;

    private static readonly IReadOnlyDictionary<string, GameRecord> NoGames = new Dictionary<string, GameRecord>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, GameRecord> Games { get; init; } = Games ?? NoGames;

    public static LearnerProgress Empty(DateTimeOffset now) => new(
        CurrentSchemaVersion,
        now,
        new Dictionary<string, LessonRecord>(StringComparer.Ordinal),
        new Dictionary<string, ReviewCard>(StringComparer.Ordinal),
        [],
        0);

    public static string LessonKey(string course, string lesson) => $"{course}/{lesson}";

    /// <summary>Key thành tích trò chơi, VD <c>"mon-an/match"</c>.</summary>
    public static string GameKey(string topic, string game) => $"{topic}/{game}";
}

/// <summary>Thành tích tốt nhất của một trò chơi trong một chủ đề (T12.5).</summary>
/// <param name="Stars">Số sao cao nhất (1–3).</param>
/// <param name="BestTimeMs">Thời gian tốt nhất (ms, đã cộng giây phạt) — chỉ trò ghép cặp, trò khác null.</param>
/// <param name="Plays">Số lượt đã chơi xong.</param>
public sealed record GameRecord(int Stars, int? BestTimeMs, int Plays, DateTimeOffset LastPlayedAt);

public enum LessonStatus
{
    InProgress,
    Completed,
}

/// <param name="BestScore">Điểm cao nhất (0–100%).</param>
public sealed record LessonRecord(LessonStatus Status, int BestScore, DateTimeOffset? CompletedAt);

public enum ItemType
{
    Vocab,
    Hangul,
}

/// <summary>Thẻ ôn tập SRS (SM-2 rút gọn — ARCHITECTURE §7).</summary>
public sealed record ReviewCard(
    string ItemId,
    ItemType ItemType,
    double Ease,
    int IntervalDays,
    int Repetitions,
    DateTimeOffset DueAt,
    DateTimeOffset? LastReviewedAt)
{
    public const double DefaultEase = 2.5;
    public const double MinEase = 1.3;
    public const double MaxEase = 5.0;
    public const int MaxIntervalDays = 3650;
}

/// <summary>Hoạt động một ngày (giờ Việt Nam).</summary>
public sealed record DailyActivity(DateOnly Date, int Xp, int Reviews);
