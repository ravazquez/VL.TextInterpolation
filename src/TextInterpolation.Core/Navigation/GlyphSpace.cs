using VL.TextInterpolation.Dictionaries;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The appearance sense: closeness is how similar words <i>look</i> (docs/DESIGN.md §2). It is
/// Orthographic with a glyph-shape substitution cost — replacing visually-similar glyphs
/// (o↔0, l↔1, b↔d) is cheap, so morphs step through look-alike words. Sibling to Phonetic
/// (sound), Orthographic (spelling), and the future Semantic (meaning).
/// </summary>
public sealed class GlyphSpace : WeightedEditDistanceSpace
{
    /// <summary>Creates the space over a dictionary.</summary>
    public GlyphSpace(IWordDictionary dictionary, int maxEditDistance = 1)
        : base(dictionary, maxEditDistance) { }

    /// <summary>Creates the space from a word list, building a neighbour index over it.</summary>
    public GlyphSpace(IEnumerable<string> vocabulary, int maxEditDistance = 1)
        : base(BuildIndexed(vocabulary), maxEditDistance) { }

    /// <inheritdoc />
    public override string Name => "Glyph";

    /// <summary>Appearance: substituting visually-similar glyphs is cheap (docs/DESIGN.md §2).</summary>
    protected override float SubstitutionCost(char a, char b) => GlyphSimilarity.Distance(a, b);
}
