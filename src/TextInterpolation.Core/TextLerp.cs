namespace VL.TextInterpolation;

/// <summary>
/// Main entry point for text interpolation operations.
/// Provides static methods that map directly to VL nodes.
/// </summary>
public static class TextLerp
{
    /// <summary>
    /// Interpolates between two strings using the default space.
    /// </summary>
    /// <param name="from">Source text (at progress = 0).</param>
    /// <param name="to">Target text (at progress = 1).</param>
    /// <param name="progress">Interpolation progress from 0 to 1.</param>
    /// <returns>The interpolation result with text and metadata.</returns>
    /// <remarks>
    /// In VL this appears as: Lerp [Text.Interpolation]
    /// </remarks>
    public static InterpolationResult Lerp(string from, string to, float progress)
    {
        return Lerp(from, to, progress, TextSpaces.Default);
    }
    
    /// <summary>
    /// Interpolates between two strings using a specified space.
    /// </summary>
    /// <param name="from">Source text (at progress = 0).</param>
    /// <param name="to">Target text (at progress = 1).</param>
    /// <param name="progress">Interpolation progress from 0 to 1.</param>
    /// <param name="space">The text space to use for interpolation.</param>
    /// <returns>The interpolation result with text and metadata.</returns>
    /// <remarks>
    /// In VL this appears as: Lerp [Text.Interpolation] with an optional Space pin.
    /// </remarks>
    public static InterpolationResult Lerp(string from, string to, float progress, ITextSpace? space)
    {
        space ??= TextSpaces.Default;
        return space.Interpolate(from ?? string.Empty, to ?? string.Empty, progress);
    }
    
    /// <summary>
    /// Samples multiple progress values and returns results as a sequence.
    /// Useful for generating animation frames or previews.
    /// </summary>
    /// <param name="from">Source text.</param>
    /// <param name="to">Target text.</param>
    /// <param name="sampleCount">Number of samples to generate.</param>
    /// <param name="space">The text space to use.</param>
    /// <returns>Sequence of interpolation results from progress 0 to 1.</returns>
    /// <remarks>
    /// In VL this appears as: Lerp (Sample) [Text.Interpolation]
    /// Returns a Sequence that can be converted to Spread.
    /// </remarks>
    public static IEnumerable<InterpolationResult> Sample(
        string from, 
        string to, 
        int sampleCount = 10, 
        ITextSpace? space = null)
    {
        if (sampleCount < 2) sampleCount = 2;
        space ??= TextSpaces.Default;
        
        for (int i = 0; i < sampleCount; i++)
        {
            float progress = (float)i / (sampleCount - 1);
            yield return space.Interpolate(from ?? string.Empty, to ?? string.Empty, progress);
        }
    }
    
    /// <summary>
    /// Gets just the interpolated text string without metadata.
    /// Convenience method for simple use cases.
    /// </summary>
    /// <param name="from">Source text.</param>
    /// <param name="to">Target text.</param>
    /// <param name="progress">Interpolation progress from 0 to 1.</param>
    /// <param name="space">The text space to use.</param>
    /// <returns>The interpolated text string.</returns>
    /// <remarks>
    /// In VL this could be a version: Lerp (Text Only) [Text.Interpolation]
    /// </remarks>
    public static string LerpText(string from, string to, float progress, ITextSpace? space = null)
    {
        return Lerp(from, to, progress, space).Text;
    }
}
