using System.Text;
using System.Text.RegularExpressions;

namespace Hanbit.Domain.Vocab;

/// <summary>
/// Đọc chữ số thành chữ Hàn (T12.6) — máy nhận dạng giọng nói hay trả "6월", "1개", "20639" thay vì chữ Hàn.
/// Hán-Hàn đến 99.999.999 (bỏ 일 trước 십/백/천/만), thuần Hàn 1–99 (dạng đầy đủ 하나 và dạng đứng trước danh từ 한/두/세/네/스무),
/// tháng 6/10 → 유월/시월.
/// </summary>
public static partial class KoreanNumbers
{
    private const string SinoDigits = "영일이삼사오육칠팔구";
    private static readonly string[] SinoSmallUnits = ["", "십", "백", "천"];
    private static readonly string[] NativeOnes = ["", "하나", "둘", "셋", "넷", "다섯", "여섯", "일곱", "여덟", "아홉"];
    private static readonly string[] NativeOnesAttributive = ["", "한", "두", "세", "네", "다섯", "여섯", "일곱", "여덟", "아홉"];
    private static readonly string[] NativeTens = ["", "열", "스물", "서른", "마흔", "쉰", "예순", "일흔", "여든", "아흔"];

    [GeneratedRegex(@"\d+")]
    private static partial Regex DigitRun();

    /// <summary>Số Hán-Hàn: 0 → 영, 10 → 십, 20639 → 이만육백삼십구. Ngoài 0–99.999.999 → null.</summary>
    public static string? Sino(long number)
    {
        if (number is < 0 or > 99_999_999)
        {
            return null;
        }

        if (number == 0)
        {
            return "영";
        }

        var result = new StringBuilder();
        var man = number / 10_000;
        var rest = number % 10_000;
        if (man > 0)
        {
            result.Append(man == 1 ? string.Empty : SinoBelow10000((int)man)).Append('만');
        }

        result.Append(SinoBelow10000((int)rest));
        return result.ToString();
    }

    private static string SinoBelow10000(int number)
    {
        var result = new StringBuilder();
        for (var unit = 3; unit >= 0; unit--)
        {
            var digit = number / (int)Math.Pow(10, unit) % 10;
            if (digit == 0)
            {
                continue;
            }

            if (digit != 1 || unit == 0)
            {
                result.Append(SinoDigits[digit]);
            }

            result.Append(SinoSmallUnits[unit]);
        }

        return result.ToString();
    }

    /// <summary>Số thuần Hàn 1–99: 11 → 열하나 (đứng trước danh từ: 열한), 20 → 스물 (스무). Ngoài khoảng → null.</summary>
    public static string? Native(int number, bool attributive = false)
    {
        if (number is < 1 or > 99)
        {
            return null;
        }

        var tens = number / 10;
        var ones = number % 10;
        if (attributive && number == 20)
        {
            return "스무";
        }

        return NativeTens[tens] + (attributive ? NativeOnesAttributive : NativeOnes)[ones];
    }

    /// <summary>
    /// Các cách đọc của câu có chữ số (tối đa 3: Hán-Hàn, thuần Hàn, thuần Hàn trước danh từ). Không có chữ số → chỉ chính câu đó.
    /// </summary>
    public static IReadOnlyList<string> Readings(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!DigitRun().IsMatch(text))
        {
            return [text];
        }

        var sino = DigitRun().Replace(text, m => SinoWithMonth(m, text));
        var native = DigitRun().Replace(text, m => ReadNative(m.Value, attributive: false));
        var attributive = DigitRun().Replace(text, m => ReadNative(m.Value, attributive: true));
        return new[] { sino, native, attributive }.Distinct(StringComparer.Ordinal).ToList();
    }

    private static string SinoWithMonth(Match match, string text)
    {
        var isMonth = match.Index + match.Length < text.Length && text[match.Index + match.Length] == '월';
        if (isMonth && match.Value.TrimStart('0') is "6" or "10")
        {
            return match.Value.TrimStart('0') == "6" ? "유" : "시";
        }

        return long.TryParse(match.Value, out var number) ? Sino(number) ?? match.Value : match.Value;
    }

    private static string ReadNative(string digits, bool attributive) =>
        int.TryParse(digits, out var number) && Native(number, attributive) is { } native
            ? native
            : long.TryParse(digits, out var big) ? Sino(big) ?? digits : digits;
}
