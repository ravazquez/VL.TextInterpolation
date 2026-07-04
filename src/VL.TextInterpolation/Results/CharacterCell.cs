namespace VL.TextInterpolation.Results;

/// <summary>Where an output character came from (docs/DESIGN.md §10).</summary>
public enum CellOrigin
{
    /// <summary>Inherited unchanged from the source text.</summary>
    Source,
    /// <summary>Arrived at / inherited from the target text.</summary>
    Target,
    /// <summary>Invented in between — belongs to neither source nor target.</summary>
    Invented,
}

/// <summary>
/// Per-character data: the one unit every space can always produce (docs/DESIGN.md §10).
/// </summary>
/// <param name="Character">The glyph at this position.</param>
/// <param name="Origin">Whether it came from source, target, or was invented.</param>
/// <param name="LocalProgress">How far this character is through its own transition (0..1).</param>
/// <param name="SourceIndex">Index of the source UNIT (word/character) this cell's track came from, or -1 (appearing, or a joiner like the space between words).</param>
/// <param name="TargetIndex">Index of the target UNIT this cell's track is going to, or -1 (disappearing, or a joiner).</param>
public readonly record struct CharacterCell(
    char Character,
    CellOrigin Origin,
    float LocalProgress,
    int SourceIndex = -1,
    int TargetIndex = -1
);
