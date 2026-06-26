using VL.TextInterpolation.Dictionaries;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The spelling sense: closeness is orthographic similarity — plain Levenshtein edit distance,
/// where any letter substitution costs the same. Sibling to Phonetic (sound), Glyph (appearance),
/// and the future Semantic (meaning). Backed by a word dictionary (docs/DESIGN.md §2, §11).
/// </summary>
public sealed class OrthographicSpace : WeightedEditDistanceSpace
{
    /// <summary>Creates the space over a dictionary.</summary>
    public OrthographicSpace(IWordDictionary dictionary, int maxEditDistance = 1)
        : base(dictionary, maxEditDistance) { }

    /// <summary>Creates the space from a word list, building a neighbour index over it.</summary>
    public OrthographicSpace(IEnumerable<string> vocabulary, int maxEditDistance = 1)
        : base(BuildIndexed(vocabulary), maxEditDistance) { }

    /// <inheritdoc />
    public override string Name => "Orthographic";

    /// <summary>Spelling cares only whether two letters are the same.</summary>
    protected override float SubstitutionCost(char a, char b)
        => char.ToLowerInvariant(a) == char.ToLowerInvariant(b) ? 0f : 1f;
}
