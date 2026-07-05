namespace VL.TextInterpolation;

/// <summary>
/// The element kind a space lays out (docs/DESIGN.md §2): the granularity is what the
/// elements ARE. Higher levels of the unit hierarchy (lines, sentences — §7) are a
/// deferred design and will be added here when the pipeline can actually produce them.
/// </summary>
public enum Granularity
{
    /// <summary>Elements are characters (text elements/grapheme clusters).</summary>
    Character,

    /// <summary>Elements are words.</summary>
    Word,
}
