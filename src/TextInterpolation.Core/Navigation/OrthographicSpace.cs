using VL.TextInterpolation.Dictionaries;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The spelling sense: closeness is orthographic similarity, measured as normalised
/// Levenshtein edit distance. Proposes neighbours from a word <b>dictionary</b>, using the
/// dictionary's index (its preprocessing) for fast lookups over large vocabularies.
/// Sibling to the Phonetic (sound) and Semantic (meaning) spaces.
/// </summary>
public sealed class OrthographicSpace : ISpace
{
    private readonly IWordDictionary _dictionary;
    private readonly int _maxEditDistance;

    /// <summary>Creates a space backed by a word dictionary.</summary>
    /// <param name="dictionary">The vocabulary the space steps through (index it for speed on large sets).</param>
    /// <param name="maxEditDistance">How many edits a proposed neighbour may differ by (default 1 = a word ladder).</param>
    public OrthographicSpace(IWordDictionary dictionary, int maxEditDistance = 1)
    {
        _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
        _maxEditDistance = Math.Max(1, maxEditDistance);
    }

    /// <summary>Creates a space from a word list, building a neighbour index over it (the preprocessing step).</summary>
    public OrthographicSpace(IEnumerable<string> vocabulary, int maxEditDistance = 1)
        : this(BuildIndexed(vocabulary), maxEditDistance) { }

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
        => _dictionary.GetNeighbors(word, _maxEditDistance)
            .OrderBy(w => EditDistance(word, w))
            .Take(count);

    private static IWordDictionary BuildIndexed(IEnumerable<string> vocabulary)
    {
        var dictionary = new PerformantDictionary(new HashSetDictionary(vocabulary, "Orthographic vocabulary"));
        if (!dictionary.IsIndexed)
            dictionary.BuildIndex();
        return dictionary;
    }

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
