namespace VL.TextInterpolation;

/// <summary>
/// Defines the level at which text interpolation operates.
/// Each space may interpret these differently or support only a subset.
/// </summary>
public enum Granularity
{
    /// <summary>
    /// Interpolate at the character level. 
    /// Each character transitions independently.
    /// </summary>
    Character,
    
    /// <summary>
    /// Interpolate at the word level.
    /// Words are treated as atomic units.
    /// </summary>
    Word,
    
    /// <summary>
    /// Interpolate at the sentence level.
    /// Sentences are treated as atomic units.
    /// </summary>
    Sentence,
    
    /// <summary>
    /// Interpolate at the line level.
    /// Lines (separated by newlines) are treated as atomic units.
    /// </summary>
    Line
}
