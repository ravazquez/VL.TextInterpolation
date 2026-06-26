namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Visual similarity between characters — how alike two glyphs <i>look</i> (docs/DESIGN.md §2).
/// v1 is a curated confusables/homoglyph table (inspired by Unicode confusables); a
/// font-rendering-based measure is a future upgrade. Distance is 0 (identical) … 1 (unrelated),
/// case-insensitive and symmetric.
/// </summary>
public static class GlyphSimilarity
{
    private static readonly Dictionary<(char, char), float> Pairs = Build();

    /// <summary>Visual distance between two characters: 0 = look identical, 1 = unrelated shapes.</summary>
    public static float Distance(char a, char b)
    {
        char la = char.ToLowerInvariant(a);
        char lb = char.ToLowerInvariant(b);
        if (la == lb) return 0f;
        var key = la < lb ? (la, lb) : (lb, la);
        return Pairs.TryGetValue(key, out var distance) ? distance : 1f;
    }

    private static Dictionary<(char, char), float> Build()
    {
        var pairs = new Dictionary<(char, char), float>();
        void Add(char x, char y, float d) => pairs[x < y ? (x, y) : (y, x)] = d;

        // round / oval
        Add('o', '0', 0.10f); Add('o', 'c', 0.30f); Add('o', 'e', 0.30f);
        Add('o', 'a', 0.40f); Add('c', 'e', 0.25f); Add('o', 'q', 0.35f); Add('a', 'e', 0.40f);
        // vertical strokes
        Add('l', '1', 0.10f); Add('l', 'i', 0.25f); Add('i', '1', 0.30f);
        Add('l', 'j', 0.35f); Add('i', 'j', 0.20f); Add('l', 't', 0.40f); Add('l', '|', 0.10f);
        // bowls + stems (rotations / reflections)
        Add('b', 'd', 0.30f); Add('b', 'p', 0.30f); Add('d', 'q', 0.30f); Add('p', 'q', 0.20f);
        Add('b', 'q', 0.40f); Add('d', 'p', 0.40f); Add('b', 'h', 0.35f); Add('g', 'q', 0.35f); Add('g', '9', 0.30f);
        // arches / humps
        Add('n', 'm', 0.30f); Add('n', 'h', 0.30f); Add('n', 'r', 0.30f);
        Add('m', 'w', 0.40f); Add('u', 'n', 0.30f);
        // open bottoms
        Add('u', 'v', 0.25f); Add('v', 'w', 0.30f); Add('v', 'y', 0.30f); Add('u', 'w', 0.40f); Add('y', 'g', 0.40f);
        // zigzag / digit homoglyphs
        Add('s', '5', 0.30f); Add('s', 'z', 0.35f); Add('z', '2', 0.30f); Add('g', '6', 0.40f); Add('t', '7', 0.45f);
        // misc
        Add('f', 't', 0.35f); Add('k', 'x', 0.45f); Add('r', 'n', 0.35f);

        return pairs;
    }
}
