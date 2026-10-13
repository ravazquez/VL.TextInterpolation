namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Shared base for word spaces whose closeness is a weighted character edit distance over a
/// vocabulary (docs/DESIGN.md §2). Subclasses only define the per-character substitution cost —
/// binary for Orthographic (spelling), glyph-shape for Glyph (appearance). Proposals come from
/// the vocabulary's indexed neighbours, ranked by this distance.
/// </summary>
public abstract class WeightedEditDistanceSpace : ISpace
{
    private readonly VocabularyIndex _index;

    /// <summary>Creates the space over a vocabulary, indexing it once for neighbour lookup.</summary>
    /// <param name="vocabulary">The words stepped through (e.g. a semantic pack's words).</param>
    /// <param name="maxEditDistance">How many edits a proposed neighbour may differ by.</param>
    protected WeightedEditDistanceSpace(IEnumerable<string> vocabulary, int maxEditDistance)
        => _index = new VocabularyIndex(vocabulary, maxEditDistance);

    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <summary>Cost of replacing <paramref name="a"/> with <paramref name="b"/>: 0 = identical, 1 = maximally different.</summary>
    protected abstract float SubstitutionCost(char a, char b);

    /// <inheritdoc />
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        int max = Math.Max(a.Length, b.Length);
        return max == 0 ? 0f : WeightedEditDistance(a, b) / max;
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string word, int count)
        => _index.Neighbors(word)
            .OrderBy(w => Distance(word, w))
            .Take(count);

    private float WeightedEditDistance(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;

        var prev = new float[b.Length + 1];
        var curr = new float[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            curr[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                float substitute = prev[j - 1] + SubstitutionCost(a[i - 1], b[j - 1]);
                float delete = prev[j] + 1f;
                float insert = curr[j - 1] + 1f;
                curr[j] = Math.Min(substitute, Math.Min(delete, insert));
            }
            (prev, curr) = (curr, prev);
        }
        return prev[b.Length];
    }
}
