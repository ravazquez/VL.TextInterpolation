namespace VL.TextInterpolation;

/// <summary>
/// Maps the progress value through a custom function before passing to inner space.
/// More flexible than EasedSpace - allows any progress transformation.
/// 
/// <para>
/// Use cases:
/// - Remap progress range (e.g., 0.2-0.8 → 0-1)
/// - Apply custom curves
/// - Create ping-pong effects
/// </para>
/// </summary>
/// <param name="InnerSpace">The space to wrap.</param>
/// <param name="ProgressMapper">Function to transform progress value.</param>
public sealed record MappedSpace(
    ITextSpace InnerSpace,
    Func<float, float> ProgressMapper
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => $"{InnerSpace.DisplayName} (Mapped)";
    
    /// <inheritdoc />
    public override string Description => 
        $"Applies custom progress mapping to {InnerSpace.DisplayName}.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        InnerSpace.Tags.Concat(new[] { "mapped", "remap", "transform" });
    
    /// <inheritdoc />
    public override Granularity Granularity => InnerSpace.Granularity;

    /// <summary>
    /// Creates a mapped space that remaps progress from one range to another.
    /// </summary>
    public static MappedSpace Remap(ITextSpace inner, float fromMin, float fromMax, float toMin = 0f, float toMax = 1f)
    {
        return new MappedSpace(inner, p =>
        {
            float normalized = (p - fromMin) / (fromMax - fromMin);
            return toMin + normalized * (toMax - toMin);
        });
    }
    
    /// <summary>
    /// Creates a ping-pong effect (0→1→0 as progress goes 0→1).
    /// </summary>
    public static MappedSpace PingPong(ITextSpace inner)
    {
        return new MappedSpace(inner, p => 
            p < 0.5f ? p * 2f : 2f - p * 2f);
    }
    
    /// <summary>
    /// Creates a stepped/quantized progress effect.
    /// </summary>
    public static MappedSpace Stepped(ITextSpace inner, int steps)
    {
        return new MappedSpace(inner, p => 
            MathF.Floor(p * steps) / (steps - 1));
    }
    
    /// <summary>
    /// Delays the start of the animation.
    /// </summary>
    public static MappedSpace Delayed(ITextSpace inner, float delay)
    {
        return new MappedSpace(inner, p => 
            Math.Max(0f, (p - delay) / (1f - delay)));
    }

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        float mappedProgress = Math.Clamp(ProgressMapper(progress), 0f, 1f);
        return InnerSpace.Interpolate(from, to, mappedProgress);
    }
}
