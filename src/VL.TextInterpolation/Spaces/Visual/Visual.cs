namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Visual: closeness by look — the edit distance where replacing a letter with a look-alike is
/// cheap (o↔0, l↔1, b↔d; see <see cref="VisualDistance"/>), so journeys step through words that
/// look alike (docs/DESIGN.md §2). Backed by a vocabulary — typically a semantic pack's words.
/// Siblings: <see cref="Orthographic"/> (spelling), <see cref="Phonetic"/> (sound), <see cref="Semantic"/> (meaning).
/// </summary>
public sealed class Visual : ISpace
{
    private readonly VocabularyIndex _vocabulary;
    private readonly EditDistance _distance = new(VisualDistance.Between);

    /// <summary>Creates the space over a word list, indexing it once for neighbor lookup.</summary>
    /// <param name="vocabulary">The words a journey may step through.</param>
    /// <param name="maxEditDistance">How many letter edits a proposed neighbor may be away.</param>
    public Visual(IEnumerable<string> vocabulary, int maxEditDistance = 1)
        => _vocabulary = new VocabularyIndex(vocabulary, maxEditDistance);

    /// <inheritdoc />
    public string Name => "Visual";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b) => _distance.Between(a, b);

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
        => _vocabulary.Neighbors(element).OrderBy(word => Distance(element, word)).Take(count);
}
