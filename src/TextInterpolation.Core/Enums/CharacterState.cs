namespace VL.TextInterpolation;

/// <summary>
/// Describes the state of a character during interpolation.
/// Useful for per-character styling, animation, or visualization.
/// </summary>
public enum CharacterState
{
    /// <summary>
    /// Character is from the source string and hasn't changed.
    /// </summary>
    Source,
    
    /// <summary>
    /// Character is from the target string (already arrived).
    /// </summary>
    Target,
    
    /// <summary>
    /// Character is currently transitioning between source and target.
    /// </summary>
    Transitioning,
    
    /// <summary>
    /// Character is an intermediate value (not from source or target).
    /// Common in ASCII cycling or shuffle spaces.
    /// </summary>
    Intermediate,
    
    /// <summary>
    /// Character is a filler/padding (when strings have different lengths).
    /// </summary>
    Padding,
    
    /// <summary>
    /// Character is whitespace being preserved.
    /// </summary>
    Whitespace
}
