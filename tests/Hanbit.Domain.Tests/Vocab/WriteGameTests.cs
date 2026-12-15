using System.Text;

using Hanbit.Domain.Content;
using Hanbit.Domain.Vocab;

using Shouldly;

namespace Hanbit.Domain.Tests.Vocab;

public class WriteGameTests
{
    private static TopicWord Word(string ko, params string[] answers) =>
        new("w1", ko, "nghĩa", [2], answers.Length > 0 ? answers : null);

    [Theory]
    [InlineData("이만 육백삼십구", "이만육백삼십구")]
    [InlineData(" 얼마예요? ", "얼마예요")]
    [InlineData("네, 여기 있어요.", "네여기있어요")]
    [InlineData("N 주세요.", "n주세요")]
    [InlineData(null, "")]
    public void Compact_KeepsLettersAndDigitsLowercase(string? text, string expected)
    {
        WriteGame.Compact(text).ShouldBe(expected);
    }

    [Theory]
    [InlineData("우산", "우산", true)]
    [InlineData("우산", " 우 산 ", true)]
    [InlineData("얼마예요?", "얼마예요", true)]
    [InlineData("비가 오다", "비가오다", true)]
    [InlineData("밑 / 아래", "아래", true)]
    [InlineData("밑 / 아래", "밑", true)]
    [InlineData("밑 / 아래", "밑 / 아래", false)] // dạng hiển thị không phải đáp án khi có answers
    [InlineData("우산", "우선", false)]
    [InlineData("우산", "", false)]
    [InlineData("우산", null, false)]
    public void IsCorrect_IgnoresSpacingPunctuation_AcceptsAlternatives(string ko, string? answer, bool expected)
    {
        var word = ko == "밑 / 아래" ? Word(ko, "밑", "아래") : Word(ko);

        WriteGame.IsCorrect(word, answer).ShouldBe(expected);
    }

    [Fact]
    public void IsCorrect_DecomposedJamoInput_IsNormalized()
    {
        WriteGame.IsCorrect(Word("우산"), "우산".Normalize(NormalizationForm.FormD)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("우산", "우선", "Âm tiết 2: 선 → 산 (nguyên âm ㅓ → ㅏ)")]
    [InlineData("책", "채", "Âm tiết 1: 채 → 책 (thiếu patchim ㄱ)")]
    [InlineData("자", "작", "Âm tiết 1: 작 → 자 (thừa patchim ㄱ)")]
    [InlineData("공책", "곰책", "Âm tiết 1: 곰 → 공 (patchim ㅁ → ㅇ)")]
    [InlineData("커피", "거피", "Âm tiết 1: 거 → 커 (phụ âm đầu ㄱ → ㅋ)")]
    [InlineData("냉장고", "냉장", "Đáp án có 3 âm tiết, bạn gõ 2.")]
    [InlineData("우유", "uyu", "Hãy gõ bằng chữ Hàn (bật bàn phím tiếng Hàn).")]
    public void Explain_DescribesFirstDifferences(string ko, string answer, string expected)
    {
        WriteGame.Explain(Word(ko), answer).ShouldBe([expected]);
    }

    [Fact]
    public void Explain_ComparesWithClosestAlternative()
    {
        WriteGame.Explain(Word("밑 / 아래", "밑", "아래"), "아레").ShouldBe(["Âm tiết 2: 레 → 래 (nguyên âm ㅔ → ㅐ)"]);
    }

    [Fact]
    public void Explain_CorrectOrEmpty_ReturnsNothing_AndCapsLines()
    {
        WriteGame.Explain(Word("우산"), "우산").ShouldBeEmpty();
        WriteGame.Explain(Word("우산"), "").ShouldBeEmpty();
        WriteGame.Explain(Word("가나다라마"), "카타파하자").Count.ShouldBe(WriteGame.MaxExplanations);
    }

    [Theory]
    [InlineData("냉장고", null, "냉", 3)]
    [InlineData("N 주세요.", "주세요", "주", 3)]
    [InlineData("이 + N", "이", "이", 1)]
    public void Hint_FirstSyllableAndCount_OfPrimary(string ko, string? primary, string first, int syllables)
    {
        var word = primary is null ? Word(ko) : Word(ko, primary);

        WriteGame.Hint(word).ShouldBe(new WriteHint(first, syllables));
    }

    [Fact]
    public void CreateRound_AtMostTenDistinct_Deterministic()
    {
        var words = Enumerable.Range(0, 15).Select(i => new TopicWord($"w{i}", "가", $"nghĩa {i}", [2])).ToList();
        var topic = new VocabTopic("chu-de", 1, "Chủ đề", "주제", words);

        var round = WriteGame.CreateRound(topic, 4);

        round.Count.ShouldBe(WriteGame.MaxQuestions);
        round.Select(w => w.Id).Distinct().Count().ShouldBe(WriteGame.MaxQuestions);
        WriteGame.CreateRound(topic, 4).Select(w => w.Id).ShouldBe(round.Select(w => w.Id));
    }
}
