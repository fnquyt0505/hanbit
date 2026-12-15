using Hanbit.Domain.Vocab;

using Shouldly;

namespace Hanbit.Domain.Tests.Vocab;

/// <summary>T12.6: đọc chữ số thành chữ Hàn (máy nhận dạng giọng nói hay trả chữ số).</summary>
public class KoreanNumbersTests
{
    [Theory]
    [InlineData(0, "영")]
    [InlineData(1, "일")]
    [InlineData(10, "십")]
    [InlineData(11, "십일")]
    [InlineData(25, "이십오")]
    [InlineData(100, "백")]
    [InlineData(1000, "천")]
    [InlineData(10000, "만")]
    [InlineData(53, "오십삼")]
    [InlineData(567, "오백육십칠")]
    [InlineData(2004, "이천사")]
    [InlineData(20639, "이만육백삼십구")]
    [InlineData(110000, "십일만")]
    public void Sino(long number, string expected) => KoreanNumbers.Sino(number).ShouldBe(expected);

    [Theory]
    [InlineData(-1)]
    [InlineData(100_000_000)]
    public void Sino_OutOfRange_Null(long number) => KoreanNumbers.Sino(number).ShouldBeNull();

    [Theory]
    [InlineData(1, false, "하나")]
    [InlineData(1, true, "한")]
    [InlineData(4, true, "네")]
    [InlineData(10, false, "열")]
    [InlineData(13, false, "열셋")]
    [InlineData(13, true, "열세")]
    [InlineData(20, false, "스물")]
    [InlineData(20, true, "스무")]
    [InlineData(21, true, "스물한")]
    [InlineData(99, false, "아흔아홉")]
    public void Native(int number, bool attributive, string expected) =>
        KoreanNumbers.Native(number, attributive).ShouldBe(expected);

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Native_OutOfRange_Null(int number) => KoreanNumbers.Native(number).ShouldBeNull();

    [Fact]
    public void Readings_NoDigits_Unchanged() => KoreanNumbers.Readings("학교").ShouldBe(["학교"]);

    [Fact]
    public void Readings_Counter_AllForms() =>
        KoreanNumbers.Readings("1개").ShouldBe(["일개", "하나개", "한개"]);

    [Fact]
    public void Readings_MixedManUnit() => KoreanNumbers.Readings("2만 639").ShouldContain("이만 육백삼십구");

    [Theory]
    [InlineData("6월", "유월")]
    [InlineData("10월", "시월")]
    [InlineData("3월", "삼월")]
    public void Readings_MonthExceptions(string text, string expected) =>
        KoreanNumbers.Readings(text)[0].ShouldBe(expected);
}
