namespace VL.TextInterpolation.Pairings;

/// <summary>
/// One pair of a pairing (docs/DESIGN.md §7): a source unit and the target unit it journeys to,
/// either of which may be absent — so traveling, appearing and disappearing are one shape, not
/// three special cases. A pair with both travels; an appearing unit has no source; a
/// disappearing unit has no target. Positions are the unit's index in its own sequence (-1 when
/// absent) and interpolate for reorder / collapse. Pairing runs at every granularity: the units
/// are just strings (characters, words, lines).
/// </summary>
/// <param name="Source">The source unit, or null if this unit is appearing.</param>
/// <param name="Target">The target unit, or null if this unit is disappearing.</param>
/// <param name="SourceIndex">Index in the source sequence, or -1.</param>
/// <param name="TargetIndex">Index in the target sequence, or -1.</param>
public readonly record struct Pair(
    string? Source,
    string? Target,
    int SourceIndex,
    int TargetIndex)
{
    /// <summary>Both endpoints present: this unit lerps from source to target.</summary>
    public bool IsPaired => Source is not null && Target is not null;

    /// <summary>No source: this unit appears (fades/grows in).</summary>
    public bool IsAppearing => Source is null;

    /// <summary>No target: this unit disappears (fades/shrinks out).</summary>
    public bool IsDisappearing => Target is null;
}
