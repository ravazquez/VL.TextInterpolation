using System.Collections.Immutable;

namespace VL.TextInterpolation;

/// <summary>
/// The result of a text interpolation operation.
/// Immutable record suitable for VL dataflow.
/// </summary>
/// <param name="Text">The interpolated text string.</param>
/// <param name="Progress">The global progress value (0-1) used for this interpolation.</param>
/// <param name="Characters">Per-character metadata for styling/animation.</param>
/// <param name="SourceText">The original source text.</param>
/// <param name="TargetText">The original target text.</param>
/// <param name="SpaceName">Name of the space that produced this result.</param>
/// <param name="SourceLanguage">ISO language code of source text (e.g., "es", "en"). Null if unknown.</param>
/// <param name="CurrentLanguage">ISO language code of current interpolated text. May differ during multilingual transitions.</param>
/// <param name="TargetLanguage">ISO language code of target text. Null if unknown.</param>
public sealed record InterpolationResult(
    string Text,
    float Progress,
    ImmutableArray<CharacterInfo> Characters,
    string SourceText,
    string TargetText,
    string SpaceName,
    string? SourceLanguage = null,
    string? CurrentLanguage = null,
    string? TargetLanguage = null
)
{
    /// <summary>
    /// Creates an empty/default result.
    /// </summary>
    public static InterpolationResult Empty { get; } = new(
        string.Empty,
        0f,
        ImmutableArray<CharacterInfo>.Empty,
        string.Empty,
        string.Empty,
        "None"
    );
    
    /// <summary>
    /// Creates a result representing the source text (progress = 0).
    /// </summary>
    public static InterpolationResult FromSource(string source, string target, string spaceName)
    {
        var chars = source
            .Select((c, i) => CharacterInfo.FromSource(c, i))
            .ToImmutableArray();
        
        return new InterpolationResult(source, 0f, chars, source, target, spaceName);
    }
    
    /// <summary>
    /// Creates a result representing the target text (progress = 1).
    /// </summary>
    public static InterpolationResult FromTarget(string source, string target, string spaceName)
    {
        var chars = target
            .Select((c, i) => CharacterInfo.FromTarget(c, i))
            .ToImmutableArray();
        
        return new InterpolationResult(target, 1f, chars, source, target, spaceName);
    }
    
    /// <summary>
    /// Whether the interpolation has reached the target.
    /// </summary>
    public bool IsComplete => Progress >= 1f;
    
    /// <summary>
    /// Whether the interpolation is at the source.
    /// </summary>
    public bool IsAtSource => Progress <= 0f;
    
    /// <summary>
    /// Count of characters currently transitioning.
    /// </summary>
    public int TransitioningCount => Characters.Count(c => c.State == CharacterState.Transitioning);
    
    /// <summary>
    /// Count of characters that have arrived at target.
    /// </summary>
    public int ArrivedCount => Characters.Count(c => c.State == CharacterState.Target);
}
