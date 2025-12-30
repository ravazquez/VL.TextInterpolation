namespace VL.TextInterpolation;

/// <summary>
/// Defines a strategy for interpolating between two strings.
/// Implementations should be immutable (records) for VL dataflow compatibility.
/// 
/// <para>
/// A TextSpace is analogous to a color space for color interpolation:
/// different spaces produce different intermediate values when lerping
/// from A to B, even with the same progress value.
/// </para>
/// 
/// <example>
/// Example spaces:
/// - AsciiSpace: cycles through ASCII characters
/// - ShuffleSpace: randomly scrambles characters before settling
/// - WordLadderSpace: transitions through valid dictionary words
/// - AlphabeticSpace: moves alphabetically from source to target chars
/// </example>
/// </summary>
public interface ITextSpace
{
    /// <summary>
    /// Interpolate between two strings at the given progress.
    /// </summary>
    /// <param name="from">The source text (progress = 0).</param>
    /// <param name="to">The target text (progress = 1).</param>
    /// <param name="progress">Interpolation progress, typically 0 to 1.
    /// Implementations should handle values outside this range gracefully.</param>
    /// <returns>An InterpolationResult containing the interpolated text and metadata.</returns>
    InterpolationResult Interpolate(string from, string to, float progress);
    
    /// <summary>
    /// Display name for UI, node browser, and debugging.
    /// Should be concise and descriptive (e.g., "ASCII Cycle", "Word Ladder").
    /// </summary>
    string DisplayName { get; }
    
    /// <summary>
    /// The granularity at which this space operates.
    /// </summary>
    Granularity Granularity { get; }
    
    /// <summary>
    /// Search tags for the node browser.
    /// Should be lowercase, space-separated terms not already in the name.
    /// </summary>
    IEnumerable<string> Tags { get; }
    
    /// <summary>
    /// Brief description of how this space interpolates.
    /// Used for tooltips and help.
    /// </summary>
    string Description { get; }
}
