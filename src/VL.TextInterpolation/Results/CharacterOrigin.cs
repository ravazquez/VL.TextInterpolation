namespace VL.TextInterpolation.Results;

/// <summary>Where an output character came from (docs/DESIGN.md §10).</summary>
public enum CharacterOrigin
{
    /// <summary>Inherited unchanged from the source text.</summary>
    Source,
    /// <summary>Arrived at / inherited from the target text.</summary>
    Target,
    /// <summary>Invented in between — belongs to neither source nor target.</summary>
    Invented,
}
