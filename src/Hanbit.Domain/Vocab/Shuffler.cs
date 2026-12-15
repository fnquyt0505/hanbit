namespace Hanbit.Domain.Vocab;

/// <summary>Trộn Fisher–Yates theo <see cref="Random"/> truyền vào (cùng seed → cùng thứ tự).</summary>
internal static class Shuffler
{
    public static List<T> Shuffle<T>(IEnumerable<T> items, Random random)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
