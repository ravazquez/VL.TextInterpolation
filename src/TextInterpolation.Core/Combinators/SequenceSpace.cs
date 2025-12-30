namespace VL.TextInterpolation;

/// <summary>
/// Chains multiple spaces in sequence, each handling a portion of the total progress.
/// 
/// <para>
/// Example: Chain Typewriter (0-0.5) with Shuffle (0.5-1.0) to first erase/type,
/// then shuffle into the final text.
/// </para>
/// </summary>
/// <param name="Spaces">The spaces to chain, in order.</param>
/// <param name="Weights">Optional weights for each space (default: equal distribution).</param>
public sealed record SequenceSpace(
    IReadOnlyList<ITextSpace> Spaces,
    IReadOnlyList<float>? Weights = null
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Sequence";
    
    /// <inheritdoc />
    public override string Description => 
        $"Chains {Spaces.Count} spaces in sequence.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "sequence", "chain", "multi", "stages" };

    /// <summary>
    /// Creates a sequence of two spaces.
    /// </summary>
    public static SequenceSpace Of(ITextSpace first, ITextSpace second) =>
        new(new[] { first, second });
    
    /// <summary>
    /// Creates a sequence of three spaces.
    /// </summary>
    public static SequenceSpace Of(ITextSpace first, ITextSpace second, ITextSpace third) =>
        new(new[] { first, second, third });

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        if (Spaces.Count == 0)
            return InterpolationResult.FromSource(from, to, DisplayName);
        
        if (Spaces.Count == 1)
            return Spaces[0].Interpolate(from, to, progress);
        
        // Calculate normalized weights
        var weights = NormalizeWeights();
        
        // Find which space we're in and the local progress
        float accumulated = 0f;
        for (int i = 0; i < Spaces.Count; i++)
        {
            float segmentEnd = accumulated + weights[i];
            
            if (progress <= segmentEnd || i == Spaces.Count - 1)
            {
                // We're in this segment
                float localProgress = weights[i] > 0 
                    ? (progress - accumulated) / weights[i] 
                    : 0f;
                localProgress = Math.Clamp(localProgress, 0f, 1f);
                
                // For intermediate spaces, we interpolate between intermediate states
                // First space: from → intermediate
                // Middle spaces: intermediate → intermediate
                // Last space: intermediate → to
                
                string segmentFrom = i == 0 ? from : GetIntermediateText(from, to, i, Spaces.Count);
                string segmentTo = i == Spaces.Count - 1 ? to : GetIntermediateText(from, to, i + 1, Spaces.Count);
                
                return Spaces[i].Interpolate(segmentFrom, segmentTo, localProgress);
            }
            
            accumulated = segmentEnd;
        }
        
        // Fallback (shouldn't reach here)
        return Spaces[^1].Interpolate(from, to, 1f);
    }
    
    private float[] NormalizeWeights()
    {
        var result = new float[Spaces.Count];
        
        if (Weights == null || Weights.Count != Spaces.Count)
        {
            // Equal distribution
            float equal = 1f / Spaces.Count;
            for (int i = 0; i < Spaces.Count; i++)
                result[i] = equal;
        }
        else
        {
            // Normalize provided weights
            float sum = Weights.Sum();
            if (sum <= 0) sum = 1f;
            for (int i = 0; i < Spaces.Count; i++)
                result[i] = Math.Max(0, Weights[i]) / sum;
        }
        
        return result;
    }
    
    /// <summary>
    /// Gets an intermediate text state between from and to.
    /// Used to chain spaces that each do a partial transformation.
    /// </summary>
    private static string GetIntermediateText(string from, string to, int step, int totalSteps)
    {
        // Simple linear blend of characters
        // This could be made more sophisticated
        float blend = (float)step / totalSteps;
        int maxLen = Math.Max(from.Length, to.Length);
        var chars = new char[maxLen];
        
        for (int i = 0; i < maxLen; i++)
        {
            char fromChar = i < from.Length ? from[i] : ' ';
            char toChar = i < to.Length ? to[i] : ' ';
            
            // Decide based on position and blend
            float charBlend = blend + (float)i / maxLen * 0.1f; // Slight position offset
            chars[i] = charBlend > 0.5f ? toChar : fromChar;
        }
        
        return new string(chars);
    }
}
