namespace VL.TextInterpolation.Alignment;

// ─────────────────────────────────────────────────────────────────────────────
// The alignment component (docs/DESIGN.md §2). Its only job is to pair source units
// with target units and emit tracks. It runs at every granularity — the units are
// just strings (characters, words, lines). A track is a journey with possibly-empty
// endpoints, so paired / appear / disappear are one shape, not three special cases.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// One slot in an alignment: a journey between a source unit and a target unit, either
/// of which may be absent. A paired track has both; an appearing unit has no source; a
/// disappearing unit has no target. Positions are the unit's index in its own sequence
/// (-1 when absent) and interpolate for reorder / collapse (docs/DESIGN.md §2).
/// </summary>
/// <param name="Source">The source unit, or null if this unit is appearing.</param>
/// <param name="Target">The target unit, or null if this unit is disappearing.</param>
/// <param name="SourcePosition">Index in the source sequence, or -1.</param>
/// <param name="TargetPosition">Index in the target sequence, or -1.</param>
public readonly record struct Track(
    string? Source,
    string? Target,
    int SourcePosition,
    int TargetPosition)
{
    /// <summary>Both endpoints present: this unit lerps from source to target.</summary>
    public bool IsPaired => Source is not null && Target is not null;

    /// <summary>No source: this unit appears (fades/grows in).</summary>
    public bool IsAppearing => Source is null;

    /// <summary>No target: this unit disappears (fades/shrinks out).</summary>
    public bool IsDisappearing => Target is null;
}
