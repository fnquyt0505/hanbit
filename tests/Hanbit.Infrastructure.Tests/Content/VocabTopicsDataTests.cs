using Hanbit.Domain.Vocab;
using Hanbit.Infrastructure.Content;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hanbit.Infrastructure.Tests.Content;

/// <summary>Dữ liệu thật content/topics (giai đoạn 12): mọi từ chơi được ở mọi trò.</summary>
public sealed class VocabTopicsDataTests : IDisposable
{
    private static readonly string ContentRoot = Path.Combine(RepoRoot.Find(), "content");

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    public void Dispose() => _cache.Dispose();

    private JsonContentRepository CreateRepository() =>
        new(_cache, Options.Create(new ContentOptions { RootPath = ContentRoot }));

    [Fact]
    public async Task Topics_AreTwentyInOrder_With392Items()
    {
        var topics = await CreateRepository().GetVocabTopicsAsync(CancellationToken.None);

        topics.Select(t => t.Order).ShouldBe(Enumerable.Range(1, 20));
        topics.Sum(t => t.Words.Count).ShouldBe(392);
    }

    [Fact]
    public async Task EveryWord_BuildsPuzzleWithDistractors()
    {
        var topics = await CreateRepository().GetVocabTopicsAsync(CancellationToken.None);

        foreach (var word in topics.SelectMany(t => t.Words))
        {
            var tokens = BuildGame.Tokens(word.Primary);
            tokens.ShouldNotBeEmpty(word.Id);
            for (var seed = 0; seed < 5; seed++)
            {
                var puzzle = BuildGame.CreatePuzzle(word, new Random(seed));
                puzzle.Blocks.Count.ShouldBeGreaterThan(tokens.Count, $"{word.Id} {word.Ko}");
                puzzle.SlotGroups.Sum().ShouldBe(tokens.Count, word.Id);
            }
        }
    }

    [Fact]
    public async Task EveryTopic_MatchBoards_CoverWordsWithoutDuplicateKo()
    {
        var topics = await CreateRepository().GetVocabTopicsAsync(CancellationToken.None);

        foreach (var topic in topics)
        {
            var boards = MatchGame.CreateBoards(topic, seed: 1);
            boards.ShouldNotBeEmpty(topic.Slug);
            boards.ShouldAllBe(b => b.Words.Select(w => w.Ko).Distinct().Count() == b.Words.Count);
        }
    }

    /// <summary>T12.6: đọc đúng (máy nghe ra đúng dạng chuẩn) → 100% với mọi từ thật.</summary>
    [Fact]
    public async Task EveryWord_SpokenExactly_Scores100()
    {
        var topics = await CreateRepository().GetVocabTopicsAsync(CancellationToken.None);

        foreach (var word in topics.SelectMany(t => t.Words))
        {
            Hanbit.Domain.Vocab.SpeakGame.Assess(word, [word.Primary]).Percent.ShouldBe(100, word.Id);
        }
    }
}
