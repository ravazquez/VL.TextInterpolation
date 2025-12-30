namespace VL.TextInterpolation;

/// <summary>
/// Metadata about a single character in an interpolation result.
/// Immutable record for use in VL dataflow.
/// </summary>
/// <param name="Character">The character value at this position.</param>
/// <param name="State">The current state of this character.</param>
/// <param name="LocalProgress">Progress of this specific character (0-1). 
/// May differ from global progress for staggered animations.</param>
/// <param name="SourceIndex">Original index in source string (-1 if N/A).</param>
/// <param name="TargetIndex">Target index in target string (-1 if N/A).</param>
public readonly record struct CharacterInfo(
    char Character,
    CharacterState State,
    float LocalProgress,
    int SourceIndex = -1,
    int TargetIndex = -1
)
{
    /// <summary>
    /// Creates a CharacterInfo for a source character that hasn't changed.
    /// </summary>
    public static CharacterInfo FromSource(char c, int index) =>
        new(c, CharacterState.Source, 0f, SourceIndex: index);
    
    /// <summary>
    /// Creates a CharacterInfo for a target character that has arrived.
    /// </summary>
    public static CharacterInfo FromTarget(char c, int index) =>
        new(c, CharacterState.Target, 1f, TargetIndex: index);
    
    /// <summary>
    /// Creates a CharacterInfo for a transitioning character.
    /// </summary>
    public static CharacterInfo Transitioning(char c, float progress, int sourceIndex = -1, int targetIndex = -1) =>
        new(c, CharacterState.Transitioning, progress, sourceIndex, targetIndex);
    
    /// <summary>
    /// Creates a CharacterInfo for an intermediate (not source or target) character.
    /// </summary>
    public static CharacterInfo Intermediate(char c, float progress) =>
        new(c, CharacterState.Intermediate, progress);
}
