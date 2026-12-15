using Hanbit.Domain.Content;
using Hanbit.Domain.Vocab;

using Shouldly;

namespace Hanbit.Domain.Tests.Vocab;

/// <summary>T12.6: chấm phát âm từ các câu máy nhận dạng được.</summary>
public class SpeakGameTests
{
    private static TopicWord Word(string ko, params string[] answers) =>
        new("w1", ko, "nghĩa", [2], answers.Length > 0 ? answers : null);

    [Fact]
    public void Exact_100PercentPassedNoHints()
    {
        var result = SpeakGame.Assess(Word("우산"), ["우산"]);

        result.Percent.ShouldBe(100);
        result.Passed.ShouldBeTrue();
        result.Heard.ShouldBe("우산");
        result.Hints.ShouldBeEmpty();
        result.Verdict.ShouldStartWith("Xuất sắc");
    }

    [Fact]
    public void IgnoresSpacesAndPunctuation() =>
        SpeakGame.Assess(Word("비가 오다"), ["비가 오다."]).Percent.ShouldBe(100);

    [Fact]
    public void OneVowelOff_PartialScoreWithSyllableHint()
    {
        // 우산 = ㅜ ㅅ ㅏ ㄴ (ㅇ câm bỏ qua) → 우선 khác 1/4
        var result = SpeakGame.Assess(Word("우산"), ["우선"]);

        result.Percent.ShouldBe(75);
        result.Passed.ShouldBeTrue();
        result.Hints.ShouldBe(["Âm tiết 2: 선 → 산 (nguyên âm ㅓ → ㅏ)"]);
    }

    [Fact]
    public void FarOff_Fails()
    {
        var result = SpeakGame.Assess(Word("학교"), ["하고"]);

        result.Passed.ShouldBeFalse();
        result.Percent.ShouldBeLessThan(SpeakGame.PassPercent);
        result.Verdict.ShouldNotStartWith("Đạt");
    }

    [Fact]
    public void BestAlternativeAndAnswerChosen()
    {
        var result = SpeakGame.Assess(Word("밑 / 아래", "밑", "아래"), ["아니", "아래"]);

        result.Percent.ShouldBe(100);
        result.Heard.ShouldBe("아래");
    }

    [Theory]
    [InlineData("유월", "6월")]
    [InlineData("이만 육백삼십구", "20639")]
    [InlineData("하나", "1")]
    [InlineData("일", "1")]
    public void DigitsReadBeforeScoring(string ko, string heard) =>
        SpeakGame.Assess(Word(ko), [heard]).Percent.ShouldBe(100);

    [Theory]
    [InlineData("")]
    [InlineData(" |")]
    public void NothingHeard_ZeroWithAdvice(string raw)
    {
        string[] transcripts = raw.Length == 0 ? [] : raw.Split('|');
        var result = SpeakGame.Assess(Word("우산"), transcripts);

        result.Percent.ShouldBe(0);
        result.Passed.ShouldBeFalse();
        result.Heard.ShouldBeEmpty();
        result.Verdict.ShouldStartWith("Chưa nghe thấy");
    }

    [Fact]
    public void LengthMismatch_SaysSyllableCounts() =>
        SpeakGame.Assess(Word("우산"), ["우산이"]).Hints.ShouldBe(["Đáp án có 2 âm tiết, máy nghe được 3."]);

    [Theory]
    [InlineData(100, "Xuất sắc")]
    [InlineData(90, "Rất tốt")]
    [InlineData(70, "Đạt")]
    [InlineData(69, "Chưa đạt")]
    [InlineData(10, "Máy chưa nhận ra")]
    public void Verdicts(int percent, string start) => SpeakGame.Verdict(percent).ShouldStartWith(start);

    [Fact]
    public void Similarity_Symmetric_ZeroForUnrelated()
    {
        SpeakGame.Similarity("우산", "우선").ShouldBe(SpeakGame.Similarity("우선", "우산"));
        SpeakGame.Similarity("", "").ShouldBe(1);
        SpeakGame.Similarity("abc", "학교").ShouldBe(0);
    }

    [Fact]
    public void CreateRound_AtMostTenSameSeedSameOrder()
    {
        var words = Enumerable.Range(1, 15).Select(i => new TopicWord($"w{i}", $"말{i}", $"nghĩa {i}", [2])).ToList();
        var topic = new VocabTopic("t", 1, "Chủ đề", "주제", words);

        var round = SpeakGame.CreateRound(topic, 3);

        round.Count.ShouldBe(SpeakGame.MaxQuestions);
        SpeakGame.CreateRound(topic, 3).ShouldBe(round);
    }
}
