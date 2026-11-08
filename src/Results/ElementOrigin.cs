namespace VL.TextInterpolation.Results;

/// <summary>Where what an element shows comes from (docs/DESIGN.md §10).</summary>
public enum ElementOrigin
{
    /// <summary>The source element: it has not set off yet, or it is disappearing.</summary>
    Source,
    /// <summary>The target element: it has arrived, or it is appearing.</summary>
    Target,
    /// <summary>
    /// An element the journey passes through on the way — cot and cog between cat and dog — like
    /// the in-between drawings ("tweens") between two key frames of an animation.
    /// </summary>
    Tween,
}
