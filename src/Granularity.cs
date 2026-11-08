namespace VL.TextInterpolation;

/// <summary>
/// The element kind a space lays out (docs/DESIGN.md §2): the granularity is what the
/// elements ARE. The levels above them — lines and blocks (§7) — are structure, not elements:
/// no space lays them out, so TextLerp parses and pairs them itself.
/// </summary>
public enum Granularity
{
    /// <summary>Elements are characters (text elements/grapheme clusters).</summary>
    Character,

    /// <summary>Elements are words.</summary>
    Word,
}
