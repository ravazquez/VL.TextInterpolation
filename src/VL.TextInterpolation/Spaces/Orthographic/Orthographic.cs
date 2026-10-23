namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Orthographic: closeness by spelling — the orthographic (edit) distance, where replacing any
/// letter with any other costs the same (docs/DESIGN.md §2). Steps through words a few letters
/// apart (cat → cot → cog → dog). Backed by a vocabulary — typically a semantic pack's words.
/// Siblings: <see cref="Visual"/> (look), <see cref="Phonetic"/> (sound), <see cref="Semantic"/> (meaning).
/// </summary>
public sealed class Orthographic : ISpace
{
    private readonly VocabularyIndex _vocabulary;
    private readonly EditDistance _distance =
        new((a, b) => char.ToLowerInvariant(a) == char.ToLowerInvariant(b) ? 0f : 1f);

    /// <summary>Creates the space over a word list, indexing it once for neighbor lookup.</summary>
    /// <param name="vocabulary">The words a journey may step through.</param>
    /// <param name="maxEditDistance">
    /// How many letters one step may change (add, remove or replace). 2 by default: a walk still
    /// prefers one-letter steps, which cost less, and changes two only where no one-letter step
    /// leads on — so it morphs instead of ending in a jump (light → flight → flirt → dirt → dark,
    /// not light → aright → dark). 3 found the same walks on real words.
    /// </param>
    public Orthographic(IEnumerable<string> vocabulary, int maxEditDistance = 2)
        => _vocabulary = new VocabularyIndex(vocabulary, maxEditDistance);

    /// <inheritdoc />
    public string Name => "Orthographic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b) => _distance.Between(a, b);

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
        => _vocabulary.Neighbors(element).OrderBy(word => Distance(element, word)).Take(count);
}
