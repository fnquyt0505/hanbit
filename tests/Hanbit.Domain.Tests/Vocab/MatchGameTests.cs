using Hanbit.Domain.Content;
using Hanbit.Domain.Vocab;

using Shouldly;

namespace Hanbit.Domain.Tests.Vocab;

public class MatchGameTests
{
    private static VocabTopic Topic(int count, params (string Ko, string Vi)[] extra)
    {
        var words = Enumerable.Range(1, count)
            .Select(i => new TopicWord($"w{i}", $"단어{i}", $"nghĩa {i}", [2]))
            .Concat(extra.Select((e, i) => new TopicWord($"x{i}", e.Ko, e.Vi, [6])))
            .ToList();
        return new VocabTopic("chu-de", 1, "Chủ đề", "주제", words);
    }

    [Theory]
    [InlineData(4, new[] { 4 })]
    [InlineData(5, new[] { 5 })]
    [InlineData(6, new[] { 3, 3 })]
    [InlineData(9, new[] { 5, 4 })]
    [InlineData(10, new[] { 5, 5 })]
    [InlineData(64, new[] { 5, 5 })]
    public void CreateBoards_SplitsWordsIntoAtMostTwoBoardsOfFive(int count, int[] expectedSizes)
    {
        var boards = MatchGame.CreateBoards(Topic(count), seed: 7);

        boards.Select(b => b.Words.Count).ShouldBe(expectedSizes);
    }

    [Fact]
    public void CreateBoards_MeaningsArePermutationOfBoardWords_AndNoWordRepeats()
    {
        var boards = MatchGame.CreateBoards(Topic(20), seed: 3);

        foreach (var board in boards)
        {
            board.Meanings.Order(StringComparer.Ordinal).ShouldBe(board.Words.Select(w => w.Vi).Order(StringComparer.Ordinal));
        }

        var ids = boards.SelectMany(b => b.Words).Select(w => w.Id).ToList();
        ids.Distinct().Count().ShouldBe(ids.Count);
    }

    [Fact]
    public void CreateBoards_SameSeed_SameBoards_DifferentSeed_Differs()
    {
        var topic = Topic(30);

        static string Key(IReadOnlyList<MatchBoard> boards) =>
            string.Join("|", boards.Select(b => string.Join(",", b.Words.Select(w => w.Id)) + ":" + string.Join(",", b.Meanings)));

        Key(MatchGame.CreateBoards(topic, 42)).ShouldBe(Key(MatchGame.CreateBoards(topic, 42)));
        Enumerable.Range(0, 10).Select(seed => Key(MatchGame.CreateBoards(topic, seed))).Distinct().Count().ShouldBeGreaterThan(1);
    }

    [Fact]
    public void CreateBoards_SameKoDifferentMeaning_NeverInSameBoard()
    {
        var topic = Topic(3, ("분", "Vị"), ("분", "Phút"), ("묻다", "Hỏi"), ("묻다", "Chôn"));

        for (var seed = 0; seed < 200; seed++)
        {
            foreach (var board in MatchGame.CreateBoards(topic, seed))
            {
                board.Words.Select(w => w.Ko).Distinct().Count().ShouldBe(board.Words.Count, $"seed {seed}");
            }
        }
    }

    [Theory]
    [InlineData("Cái ô, dù", true)]
    [InlineData("  Cái ô, dù ", true)]
    [InlineData("Cái ô, dù", true)] // dạng tách dấu (NFD) → NFC
    [InlineData("Cái ô", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsMatch_ComparesNormalizedMeaning(string? meaning, bool expected)
    {
        var word = new TopicWord("t01-22", "우산", "Cái ô, dù", [2]);

        MatchGame.IsMatch(word, meaning).ShouldBe(expected);
    }
}
