using System.Text;

using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;
using Hanbit.Domain.Vocab;

using Shouldly;

namespace Hanbit.Domain.Tests.Vocab;

public class BuildGameTests
{
    private static TopicWord Word(string ko, params string[] answers) =>
        new("w1", ko, "nghĩa", [2], answers.Length > 0 ? answers : null);

    [Theory]
    [InlineData("냉장고", new[] { "냉", "장", "고" })]
    [InlineData("비가 오다", new[] { "비", "가", "오", "다" })]
    [InlineData("이거는 뭐예요?", new[] { "이", "거", "는", "뭐", "예", "요" })]
    [InlineData("책", new[] { "ㅊ", "ㅐ", "ㄱ" })]
    [InlineData("이", new[] { "ㅇ", "ㅣ" })]
    [InlineData("밖", new[] { "ㅂ", "ㅏ", "ㄲ" })]
    [InlineData("N", new string[0])]
    public void Tokens_SyllablesOrJamoForSingleSyllable(string text, string[] expected)
    {
        BuildGame.Tokens(text).ShouldBe(expected);
    }

    [Theory]
    [InlineData("냉장고", BuildMode.Syllable, new[] { 3 }, 2)]
    [InlineData("비가 오다", BuildMode.Syllable, new[] { 2, 2 }, 3)]
    [InlineData("오늘이 무슨 요일이에요?", BuildMode.Syllable, new[] { 3, 2, 5 }, 3)]
    [InlineData("책", BuildMode.Jamo, new[] { 3 }, 2)]
    [InlineData("귤", BuildMode.Jamo, new[] { 3 }, 2)]
    [InlineData("이", BuildMode.Jamo, new[] { 2 }, 2)]
    public void CreatePuzzle_HasAnswerBlocksPlusDistinctDistractors(string ko, BuildMode mode, int[] groups, int distractors)
    {
        var tokens = BuildGame.Tokens(ko);
        for (var seed = 0; seed < 100; seed++)
        {
            var puzzle = BuildGame.CreatePuzzle(Word(ko), new Random(seed));

            puzzle.Mode.ShouldBe(mode);
            puzzle.SlotGroups.ShouldBe(groups);
            puzzle.Blocks.Count.ShouldBe(tokens.Count + distractors, $"seed {seed}");
            var extra = puzzle.Blocks.ToList();
            foreach (var token in tokens)
            {
                extra.Remove(token).ShouldBeTrue();
            }

            extra.ShouldAllBe(b => !tokens.Contains(b));
            extra.Distinct().Count().ShouldBe(extra.Count);
            extra.ShouldAllBe(b => b.Length == 1 && (mode == BuildMode.Syllable ? HangulSyllable.IsSyllable(b[0]) : b[0] >= 'ㄱ' && b[0] <= 'ㅣ'));
            puzzle.Blocks.Take(tokens.Count).ShouldNotBe(tokens, $"seed {seed}: trộn ra đúng thứ tự đáp án");
        }
    }

    [Fact]
    public void CreatePuzzle_UsesPrimaryAnswer()
    {
        var puzzle = BuildGame.CreatePuzzle(Word("N 주세요.", "주세요", "N 주세요"), new Random(1));

        puzzle.Blocks.ShouldContain("주");
        puzzle.SlotGroups.ShouldBe([3]);
    }

    [Fact]
    public void CreateRound_TakesAtMostTenDistinctWords_Deterministic()
    {
        var words = Enumerable.Range(0, 15).Select(i => new TopicWord($"w{i}", $"가나{(char)('다' + i)}", $"nghĩa {i}", [2])).ToList();
        var topic = new VocabTopic("chu-de", 1, "Chủ đề", "주제", words);

        var round = BuildGame.CreateRound(topic, 9);

        round.Count.ShouldBe(BuildGame.MaxQuestions);
        round.Select(p => p.Word.Id).Distinct().Count().ShouldBe(BuildGame.MaxQuestions);
        BuildGame.CreateRound(topic, 9).Select(p => string.Join(",", p.Blocks)).ShouldBe(round.Select(p => string.Join(",", p.Blocks)));
    }

    [Theory]
    [InlineData("냉장고", "냉장고", true)]
    [InlineData("냉장고", "냉정고", false)]
    [InlineData("비가 오다", "비가오다", true)]
    [InlineData("책", "ㅊㅐㄱ", true)]
    [InlineData("책", "책", false)]
    [InlineData("책", null, false)]
    public void IsCorrect_ComparesJoinedBlocks(string ko, string? answer, bool expected)
    {
        BuildGame.IsCorrect(Word(ko), answer).ShouldBe(expected);
    }

    [Fact]
    public void IsCorrect_DecomposedInput_IsNormalized()
    {
        BuildGame.IsCorrect(Word("냉장고"), "냉장고".Normalize(NormalizationForm.FormD)).ShouldBeTrue();
    }
}
