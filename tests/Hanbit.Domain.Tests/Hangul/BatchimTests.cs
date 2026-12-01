using Hanbit.Domain.Hangul;

using Shouldly;

namespace Hanbit.Domain.Tests.Hangul;

public class BatchimTests
{
    private static bool HasFinal(string word, char final) =>
        word.Where(HangulSyllable.IsSyllable).Any(c => HangulSyllable.Decompose(c).FinalJamo == final);

    [Fact]
    public void Sounds_AreTheSevenRepresentativeSounds()
    {
        Batchim.Sounds.Select(s => s.Sound).ShouldBe(['ㄱ', 'ㄴ', 'ㄷ', 'ㄹ', 'ㅁ', 'ㅂ', 'ㅇ']);
    }

    [Fact]
    public void Sounds_CoverEverySingleFinalExactlyOnce()
    {
        var singles = HangulSyllable.Finals[1..].Where(f => HangulSyllable.Initials.Contains(f)).Order().ToList();

        Batchim.Sounds.SelectMany(s => s.Finals).Order().ToList().ShouldBe(singles);
        singles.Count.ShouldBe(16);
    }

    [Fact]
    public void EveryFinal_HasAtLeastOneExample_ThatReallyEndsWithIt()
    {
        foreach (var sound in Batchim.Sounds)
        {
            foreach (var final in sound.Finals)
            {
                sound.Examples.ShouldContain(e => e.Final == final, $"{sound.Sound}: thiếu ví dụ cho {final}");
            }

            foreach (var example in sound.Examples)
            {
                sound.Finals.ShouldContain(example.Final);
                HasFinal(example.Ko, example.Final).ShouldBeTrue($"{example.Ko} không có phụ âm cuối {example.Final}");
            }
        }
    }

    [Fact]
    public void Pronounced_UsesTheRepresentativeSound()
    {
        foreach (var sound in Batchim.Sounds)
        {
            foreach (var example in sound.Examples.Where(e => e.Pronounced is not null))
            {
                HasFinal(example.Pronounced!, sound.Sound).ShouldBeTrue($"{example.Ko} → [{example.Pronounced}] phải đọc thành âm {sound.Sound}");
            }
        }
    }

    [Fact]
    public void Doubles_ReadAsOneOfTheirParts_AndExamplesMatch()
    {
        var parts = new Dictionary<char, string>
        {
            ['ㄳ'] = "ㄱㅅ",
            ['ㄵ'] = "ㄴㅈ",
            ['ㄶ'] = "ㄴㅎ",
            ['ㄺ'] = "ㄹㄱ",
            ['ㄻ'] = "ㄹㅁ",
            ['ㄼ'] = "ㄹㅂ",
            ['ㄽ'] = "ㄹㅅ",
            ['ㄾ'] = "ㄹㅌ",
            ['ㄿ'] = "ㄹㅍ",
            ['ㅀ'] = "ㄹㅎ",
            ['ㅄ'] = "ㅂㅅ",
        };

        foreach (var item in Batchim.Doubles)
        {
            parts[item.Final].ShouldContain(item.ReadAs);
            HasFinal(item.Example.Ko, item.Final).ShouldBeTrue();
            HasFinal(item.Example.Pronounced!, item.ReadAs).ShouldBeTrue($"{item.Example.Ko} → [{item.Example.Pronounced}]");
        }
    }
}
