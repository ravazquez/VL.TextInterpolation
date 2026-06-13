namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The spelling sense: closeness is orthographic similarity, measured as normalised
/// Levenshtein edit distance. Proposes the nearest words from a fixed vocabulary.
/// Lightweight and data-free (a word ladder), and the simplest concrete space in the
/// navigation model — sibling to the Phonetic (sound) and Semantic (meaning) spaces.
/// </summary>
public sealed class OrthographicSpace : ISpace
{
    private readonly string[] _vocabulary;

    /// <summary>Creates a space over the given vocabulary (the words it may step through).</summary>
    public OrthographicSpace(IEnumerable<string> vocabulary)
    {
        _vocabulary = vocabulary.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <inheritdoc />
    public string Name => "Orthographic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        int max = Math.Max(a.Length, b.Length);
        return max == 0 ? 0f : (float)EditDistance(a, b) / max;
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string word, int count)
        => _vocabulary
            .Where(w => !w.Equals(word, StringComparison.OrdinalIgnoreCase))
            .OrderBy(w => EditDistance(word, w))
            .Take(count);

    // TODO(navigation): O(n) scan per call — fine for small vocabularies; index for large ones.
    private static int EditDistance(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;

        var prev = new int[b.Length + 1];
        var curr = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            curr[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                curr[j] = Math.Min(Math.Min(prev[j] + 1, curr[j - 1] + 1), prev[j - 1] + cost);
            }
            (prev, curr) = (curr, prev);
        }
        return prev[b.Length];
    }
}
