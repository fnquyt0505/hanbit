namespace Hanbit.Domain.Hangul;

/// <summary>Một từ ví dụ cho phụ âm cuối <paramref name="Final"/> (từ phải có âm tiết mang đúng phụ âm cuối đó).</summary>
/// <param name="Pronounced">Cách đọc thực tế nếu khác chữ viết (VD 앉다 → [안따]); null = đọc như viết.</param>
public sealed record BatchimExample(char Final, string Ko, string Vi, string? Pronounced = null);

/// <summary>Một âm đại diện: mọi phụ âm cuối trong <paramref name="Finals"/> khi đứng cuối đều đọc thành <paramref name="Sound"/>.</summary>
/// <param name="Sound">Âm đại diện, VD ㄱ.</param>
/// <param name="Romanization">Phiên âm Latinh của âm cuối, VD k.</param>
/// <param name="HintVi">Gợi ý đọc cho người Việt.</param>
public sealed record BatchimSound(char Sound, string Romanization, string HintVi, IReadOnlyList<char> Finals, IReadOnlyList<BatchimExample> Examples);

/// <summary>Phụ âm cuối kép: đọc phụ âm nào trong hai phụ âm.</summary>
public sealed record DoubleBatchim(char Final, char ReadAs, BatchimExample Example);

/// <summary>
/// Bảng phụ âm cuối (받침) — Hanbit tự biên soạn: 7 âm đại diện (7종성) + phụ âm cuối kép thường gặp.
/// Quy tắc phát âm chuẩn tiếng Hàn (표준 발음법 제8–11항); ví dụ là từ cơ bản.
/// </summary>
public static class Batchim
{
    public static IReadOnlyList<BatchimSound> Sounds { get; } =
    [
        new('ㄱ', "k", "như \"c\" cuối trong \"các\" — ngậm lại, không bật hơi.", ['ㄱ', 'ㅋ', 'ㄲ'],
        [
            new('ㄱ', "책", "sách"),
            new('ㅋ', "부엌", "nhà bếp", "부억"),
            new('ㄲ', "밖", "bên ngoài", "박"),
        ]),
        new('ㄴ', "n", "như \"n\" trong \"bàn\".", ['ㄴ'],
        [
            new('ㄴ', "산", "núi"),
            new('ㄴ', "눈", "mắt; tuyết"),
        ]),
        new('ㄷ', "t", "như \"t\" cuối trong \"mát\" — ngậm lại, không bật hơi. Bảy chữ cùng đọc thành âm này.", ['ㄷ', 'ㅅ', 'ㅆ', 'ㅈ', 'ㅊ', 'ㅌ', 'ㅎ'],
        [
            new('ㄷ', "곧", "ngay, sắp"),
            new('ㅅ', "옷", "quần áo", "옫"),
            new('ㅆ', "있다", "có", "읻따"),
            new('ㅈ', "낮", "ban ngày", "낟"),
            new('ㅊ', "꽃", "hoa", "꼳"),
            new('ㅌ', "밭", "ruộng", "받"),
            new('ㅎ', "히읗", "tên chữ ㅎ", "히읃"),
        ]),
        new('ㄹ', "l", "đầu lưỡi chạm nhẹ lợi trên rồi giữ — gần \"l\" nhưng không mở miệng ra.", ['ㄹ'],
        [
            new('ㄹ', "물", "nước"),
            new('ㄹ', "달", "mặt trăng"),
        ]),
        new('ㅁ', "m", "như \"m\" trong \"cơm\".", ['ㅁ'],
        [
            new('ㅁ', "밤", "đêm"),
            new('ㅁ', "사람", "người"),
        ]),
        new('ㅂ', "p", "như \"p\" cuối trong \"đẹp\" — mím môi lại, không bật hơi.", ['ㅂ', 'ㅍ'],
        [
            new('ㅂ', "밥", "cơm"),
            new('ㅍ', "앞", "phía trước", "압"),
        ]),
        new('ㅇ', "ng", "như \"ng\" trong \"sông\". Ở đầu âm tiết ㅇ câm, ở cuối mới đọc là \"ng\".", ['ㅇ'],
        [
            new('ㅇ', "강", "sông"),
            new('ㅇ', "가방", "túi xách"),
        ]),
    ];

    /// <summary>Phụ âm cuối kép thường gặp ở sơ cấp (đứng cuối hoặc trước phụ âm).</summary>
    public static IReadOnlyList<DoubleBatchim> Doubles { get; } =
    [
        new('ㄳ', 'ㄱ', new('ㄳ', "몫", "phần", "목")),
        new('ㄵ', 'ㄴ', new('ㄵ', "앉다", "ngồi", "안따")),
        new('ㄶ', 'ㄴ', new('ㄶ', "많다", "nhiều", "만타")),
        new('ㄼ', 'ㄹ', new('ㄼ', "여덟", "tám", "여덜")),
        new('ㅀ', 'ㄹ', new('ㅀ', "싫다", "ghét", "실타")),
        new('ㅄ', 'ㅂ', new('ㅄ', "없다", "không có", "업따")),
        new('ㄺ', 'ㄱ', new('ㄺ', "닭", "con gà", "닥")),
        new('ㄻ', 'ㅁ', new('ㄻ', "삶", "cuộc sống", "삼")),
    ];
}
