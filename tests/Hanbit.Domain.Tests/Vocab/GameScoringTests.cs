using Hanbit.Domain.Progress;
using Hanbit.Domain.Vocab;

using Shouldly;

namespace Hanbit.Domain.Tests.Vocab;

/// <summary>T12.5: sao + kỷ lục trò chơi ôn từ.</summary>
public class GameScoringTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(10, 10, 3)]
    [InlineData(9, 10, 3)]
    [InlineData(8, 10, 2)]
    [InlineData(6, 10, 2)]
    [InlineData(5, 10, 1)]
    [InlineData(0, 10, 1)]
    public void Accuracy_Thresholds(int correct, int total, int stars)
    {
        GameScoring.Stars(VocabGameKind.Build, new GameRun(correct, total)).ShouldBe(stars);
        GameScoring.Stars(VocabGameKind.Flashcard, new GameRun(correct, total)).ShouldBe(stars);
    }

    [Theory]
    [InlineData(8, 2, 3)] // 8 + 1 = 9/10
    [InlineData(5, 2, 2)] // 5 + 1 = 6/10
    [InlineData(4, 2, 1)] // 4 + 1 = 5/10
    public void Write_HintedAnswersCountHalf(int correct, int hinted, int stars) =>
        GameScoring.Stars(VocabGameKind.Write, new GameRun(correct, 10, Hinted: hinted)).ShouldBe(stars);

    [Fact]
    public void Write_HintedClampedToRemainingQuestions() =>
        GameScoring.Stars(VocabGameKind.Write, new GameRun(5, 10, Hinted: 50)).ShouldBe(2); // 5 + 2,5 = 7,5/10

    [Theory]
    [InlineData(0, 3)]
    [InlineData(1, 2)]
    [InlineData(3, 2)]
    [InlineData(4, 1)]
    [InlineData(40, 1)]
    public void Match_StarsByMistakes(int mistakes, int stars) =>
        GameScoring.Stars(VocabGameKind.Match, new GameRun(10, 10, Mistakes: mistakes, TimeMs: 30_000)).ShouldBe(stars);

    [Fact]
    public void Stars_ZeroTotal_StillOneStar() =>
        GameScoring.Stars(VocabGameKind.Build, new GameRun(0, 0)).ShouldBe(1);

    [Fact]
    public void Score_FirstPlay_IsNewBest()
    {
        var outcome = GameScoring.Score(VocabGameKind.Match, new GameRun(10, 10, Mistakes: 0, TimeMs: 25_000), null, Now);

        outcome.Stars.ShouldBe(3);
        outcome.NewBestStars.ShouldBeTrue();
        outcome.NewBestTime.ShouldBeTrue();
        outcome.Record.ShouldBe(new GameRecord(3, 25_000, 1, Now));
    }

    [Fact]
    public void Score_WorseRun_KeepsBestStarsAndTime_CountsPlay()
    {
        var previous = new GameRecord(3, 20_000, 4, Now.AddDays(-1));

        var outcome = GameScoring.Score(VocabGameKind.Match, new GameRun(10, 10, Mistakes: 5, TimeMs: 40_000), previous, Now);

        outcome.Stars.ShouldBe(1);
        outcome.NewBestStars.ShouldBeFalse();
        outcome.NewBestTime.ShouldBeFalse();
        outcome.Record.ShouldBe(new GameRecord(3, 20_000, 5, Now));
    }

    [Fact]
    public void Score_FasterRun_NewBestTimeEvenWithFewerStars()
    {
        var previous = new GameRecord(3, 30_000, 1, Now.AddDays(-1));

        var outcome = GameScoring.Score(VocabGameKind.Match, new GameRun(10, 10, Mistakes: 1, TimeMs: 18_000), previous, Now);

        outcome.NewBestTime.ShouldBeTrue();
        outcome.Record.Stars.ShouldBe(3);
        outcome.Record.BestTimeMs.ShouldBe(18_000);
    }

    [Fact]
    public void Score_NonMatchGame_IgnoresTime()
    {
        var outcome = GameScoring.Score(VocabGameKind.Build, new GameRun(10, 10, TimeMs: 5_000), null, Now);

        outcome.Record.BestTimeMs.ShouldBeNull();
        outcome.NewBestTime.ShouldBeFalse();
    }

    [Fact]
    public void Score_BadPreviousRecord_Clamped()
    {
        var previous = new GameRecord(99, -5, -3, Now);

        var outcome = GameScoring.Score(VocabGameKind.Build, new GameRun(5, 10), previous, Now);

        outcome.Record.Stars.ShouldBe(GameScoring.MaxStars);
        outcome.Record.BestTimeMs.ShouldBeNull();
        outcome.Record.Plays.ShouldBe(1);
    }

    [Fact]
    public void Score_MatchTimeClampedToLimit()
    {
        var outcome = GameScoring.Score(VocabGameKind.Match, new GameRun(10, 10, TimeMs: int.MaxValue), null, Now);

        outcome.Record.BestTimeMs.ShouldBe(GameScoring.MaxTimeMs);
    }

    [Theory]
    [InlineData("flashcard", VocabGameKind.Flashcard)]
    [InlineData("match", VocabGameKind.Match)]
    [InlineData("build", VocabGameKind.Build)]
    [InlineData("write", VocabGameKind.Write)]
    [InlineData("speak", VocabGameKind.Speak)]
    public void Keys_RoundTrip(string key, VocabGameKind game)
    {
        GameScoring.Key(game).ShouldBe(key);
        GameScoring.TryParse(key, out var parsed).ShouldBeTrue();
        parsed.ShouldBe(game);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Match")]
    [InlineData("ghep-cap")]
    public void TryParse_Unknown_False(string? key) => GameScoring.TryParse(key, out _).ShouldBeFalse();
}
