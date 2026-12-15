using Hanbit.Domain.Content;
using Hanbit.Domain.Hangul;

namespace Hanbit.Domain.Vocab;

/// <summary>Cách tách từ thành khối: theo âm tiết (từ ≥ 2 âm tiết) hoặc theo phụ âm/nguyên âm (từ 1 âm tiết).</summary>
public enum BuildMode
{
    Syllable,
    Jamo,
}

/// <summary>Một câu xếp chữ.</summary>
/// <param name="Blocks">Khối đúng + khối gây nhiễu, đã trộn.</param>
/// <param name="SlotGroups">Số ô theo từng cụm cách nhau bởi dấu cách, VD <c>비가 오다</c> → [2, 2].</param>
public sealed record BuildPuzzle(TopicWord Word, BuildMode Mode, IReadOnlyList<string> Blocks, IReadOnlyList<int> SlotGroups);

/// <summary>
/// Trò 3 — Nghe và xếp chữ (T12.3): nghe từ + đọc nghĩa, chạm các khối để xếp thành dạng chuẩn
/// (<see cref="TopicWord.Primary"/>; bỏ qua dấu cách và dấu câu). Khối gây nhiễu được tạo bằng cách đổi
/// một thành phần sang chữ dễ nhầm (ㅓ↔ㅏ, ㄱ↔ㅋ, patchim ㄴ↔ㅇ…) để phải nghe kỹ.
/// </summary>
public static class BuildGame
{
    public const int MaxQuestions = 10;

    // Nhóm chữ dễ nhầm (Hangul tương thích, cùng bảng chữ với HangulSyllable).
    private static readonly string[] SimilarInitials = ["ㄱㅋㄲ", "ㄷㅌㄸ", "ㅂㅍㅃ", "ㅈㅊㅉ", "ㅅㅆ", "ㄴㄹ", "ㅇㅎ", "ㅁㅂ"];
    private static readonly string[] SimilarVowels = ["ㅏㅓ", "ㅗㅜ", "ㅐㅔ", "ㅡㅜ", "ㅑㅕ", "ㅛㅠ", "ㅘㅝ", "ㅚㅙㅞ", "ㅣㅟ", "ㅢㅡ", "ㅖㅒ"];
    private static readonly string[] SimilarFinals = ["ㄱㅇ", "ㄴㅇ", "ㄴㅁ", "ㄹㄴ", "ㅂㅁ", "ㅅㄷ", "ㄱㄲㅋ"];
    private const string FinalsToAdd = "ㄴㅇㄹ";

    /// <summary>Một lượt: tối đa <see cref="MaxQuestions"/> từ ngẫu nhiên của chủ đề (cùng seed → cùng kết quả).</summary>
    public static IReadOnlyList<BuildPuzzle> CreateRound(VocabTopic topic, int seed)
    {
        ArgumentNullException.ThrowIfNull(topic);
        var random = new Random(seed);
        return Shuffler.Shuffle(topic.Words, random)
            .Where(w => Tokens(w.Primary).Count > 0)
            .Take(MaxQuestions)
            .Select(w => CreatePuzzle(w, random))
            .ToList();
    }

    public static BuildPuzzle CreatePuzzle(TopicWord word, Random random)
    {
        ArgumentNullException.ThrowIfNull(word);
        ArgumentNullException.ThrowIfNull(random);
        var tokens = Tokens(word.Primary);
        var mode = ModeOf(word.Primary);
        var distractors = mode == BuildMode.Syllable
            ? SyllableDistractors(tokens, tokens.Count <= 3 ? 2 : 3, random)
            : JamoDistractors(tokens, 2, random);

        var blocks = Shuffler.Shuffle(tokens.Concat(distractors), random);
        if (blocks.Count > 1 && blocks.Take(tokens.Count).SequenceEqual(tokens))
        {
            (blocks[0], blocks[^1]) = (blocks[^1], blocks[0]); // tránh trộn ra đúng thứ tự đáp án
        }

        return new BuildPuzzle(word, mode, blocks, SlotGroups(word.Primary, mode, tokens.Count));
    }

    /// <summary>
    /// Khối của đáp án: các âm tiết Hangul (bỏ dấu cách, dấu câu, chữ Latin); từ chỉ có 1 âm tiết → phụ âm đầu,
    /// nguyên âm, phụ âm cuối (nếu có). Không có âm tiết Hangul → rỗng.
    /// </summary>
    public static IReadOnlyList<string> Tokens(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var syllables = text.Where(HangulSyllable.IsSyllable).ToList();
        if (syllables.Count != 1)
        {
            return syllables.Select(c => c.ToString()).ToList();
        }

        var parts = HangulSyllable.Decompose(syllables[0]);
        var jamo = new List<string> { parts.InitialJamo.ToString(), parts.MedialJamo.ToString() };
        if (parts.Final != 0)
        {
            jamo.Add(parts.FinalJamo.ToString());
        }

        return jamo;
    }

    /// <summary>Câu trả lời (các khối ghép liền) có đúng dạng chuẩn của từ không.</summary>
    public static bool IsCorrect(TopicWord word, string? answer)
    {
        ArgumentNullException.ThrowIfNull(word);
        return answer is not null && string.Concat(Tokens(word.Primary)) == answer.Normalize(System.Text.NormalizationForm.FormC);
    }

    private static BuildMode ModeOf(string text) =>
        text.Count(HangulSyllable.IsSyllable) == 1 ? BuildMode.Jamo : BuildMode.Syllable;

    private static List<int> SlotGroups(string text, BuildMode mode, int tokenCount) =>
        mode == BuildMode.Jamo
            ? [tokenCount]
            : text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Count(HangulSyllable.IsSyllable))
                .Where(n => n > 0)
                .ToList();

    private static List<string> SyllableDistractors(IReadOnlyList<string> tokens, int count, Random random)
    {
        var taken = tokens.ToHashSet(StringComparer.Ordinal);
        var result = new List<string>();
        for (var attempt = 0; attempt < 100 && result.Count < count; attempt++)
        {
            var source = HangulSyllable.Decompose(tokens[random.Next(tokens.Count)][0]);
            var candidate = Mutate(source, random).ToString();
            if (taken.Add(candidate))
            {
                result.Add(candidate);
            }
        }

        return result;
    }

    private static List<string> JamoDistractors(IReadOnlyList<string> tokens, int count, Random random)
    {
        var taken = tokens.ToHashSet(StringComparer.Ordinal);
        var result = new List<string>();
        for (var attempt = 0; attempt < 100 && result.Count < count; attempt++)
        {
            // Lần lượt: một phụ âm gần giống phụ âm đầu, một nguyên âm gần giống nguyên âm.
            var index = result.Count % 2 == 0 ? 0 : 1;
            var source = tokens[index][0];
            var groups = index == 0 ? SimilarInitials : SimilarVowels;
            var pool = index == 0 ? HangulSyllable.Initials : HangulSyllable.Medials;
            var candidate = Pick(Similar(source, groups), pool, random).ToString();
            if (taken.Add(candidate))
            {
                result.Add(candidate);
            }
        }

        return result;
    }

    /// <summary>Đổi một thành phần (đầu / giữa / cuối) sang chữ dễ nhầm.</summary>
    private static char Mutate(HangulSyllable syllable, Random random)
    {
        switch (random.Next(3))
        {
            case 0:
                var initial = Pick(Similar(syllable.InitialJamo, SimilarInitials), HangulSyllable.Initials, random);
                return (syllable with { Initial = HangulSyllable.Initials.IndexOf(initial, StringComparison.Ordinal) }).Compose();
            case 1:
                var medial = Pick(Similar(syllable.MedialJamo, SimilarVowels), HangulSyllable.Medials, random);
                return (syllable with { Medial = HangulSyllable.Medials.IndexOf(medial, StringComparison.Ordinal) }).Compose();
            default:
                var final = syllable.Final == 0
                    ? FinalsToAdd[random.Next(FinalsToAdd.Length)]
                    : random.Next(3) == 0 ? '\0' : Pick(Similar(syllable.FinalJamo, SimilarFinals), HangulSyllable.Finals[1..], random);
                return (syllable with { Final = HangulSyllable.Finals.IndexOf(final, StringComparison.Ordinal) }).Compose();
        }
    }

    private static string Similar(char jamo, string[] groups) =>
        string.Concat(groups.Where(g => g.Contains(jamo, StringComparison.Ordinal)).SelectMany(g => g).Where(c => c != jamo).Distinct());

    /// <summary>Chọn ngẫu nhiên trong nhóm dễ nhầm; nhóm rỗng → chọn trong cả bảng (trừ chính nó vẫn có thể trùng — bên gọi lọc).</summary>
    private static char Pick(string similar, string fallback, Random random) =>
        similar.Length > 0 ? similar[random.Next(similar.Length)] : fallback[random.Next(fallback.Length)];

}
