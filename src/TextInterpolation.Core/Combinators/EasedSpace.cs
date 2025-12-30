namespace VL.TextInterpolation;

/// <summary>
/// Wraps another space and applies an easing function to the progress value.
/// 
/// <para>
/// This allows you to add ease-in, ease-out, or other timing curves
/// to any existing text space without modifying it.
/// </para>
/// </summary>
/// <param name="InnerSpace">The space to apply easing to.</param>
/// <param name="Easing">The easing function to apply.</param>
public sealed record EasedSpace(
    ITextSpace InnerSpace,
    EasingType Easing = EasingType.SmoothStep
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => $"{InnerSpace.DisplayName} (Eased)";
    
    /// <inheritdoc />
    public override string Description => 
        $"Applies {Easing} easing to {InnerSpace.DisplayName}.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        InnerSpace.Tags.Concat(new[] { "eased", "smooth", "curve" });
    
    /// <inheritdoc />
    public override Granularity Granularity => InnerSpace.Granularity;

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        float easedProgress = ApplyEasing(progress, Easing);
        return InnerSpace.Interpolate(from, to, easedProgress);
    }
    
    /// <summary>
    /// Applies the specified easing function to a progress value.
    /// </summary>
    public static float ApplyEasing(float t, EasingType easing)
    {
        return easing switch
        {
            EasingType.Linear => t,
            EasingType.SmoothStep => t * t * (3f - 2f * t),
            EasingType.SmootherStep => t * t * t * (t * (t * 6f - 15f) + 10f),
            EasingType.EaseInQuad => t * t,
            EasingType.EaseOutQuad => t * (2f - t),
            EasingType.EaseInOutQuad => t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) / 2f,
            EasingType.EaseInCubic => t * t * t,
            EasingType.EaseOutCubic => 1f - MathF.Pow(1f - t, 3f),
            EasingType.EaseInOutCubic => t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f,
            EasingType.EaseInExpo => t == 0f ? 0f : MathF.Pow(2f, 10f * t - 10f),
            EasingType.EaseOutExpo => t == 1f ? 1f : 1f - MathF.Pow(2f, -10f * t),
            EasingType.EaseInOutExpo => t == 0f ? 0f : t == 1f ? 1f : t < 0.5f 
                ? MathF.Pow(2f, 20f * t - 10f) / 2f 
                : (2f - MathF.Pow(2f, -20f * t + 10f)) / 2f,
            EasingType.EaseInBack => 2.70158f * t * t * t - 1.70158f * t * t,
            EasingType.EaseOutBack => 1f + 2.70158f * MathF.Pow(t - 1f, 3f) + 1.70158f * MathF.Pow(t - 1f, 2f),
            EasingType.EaseInElastic => t == 0f ? 0f : t == 1f ? 1f 
                : -MathF.Pow(2f, 10f * t - 10f) * MathF.Sin((t * 10f - 10.75f) * (2f * MathF.PI) / 3f),
            EasingType.EaseOutElastic => t == 0f ? 0f : t == 1f ? 1f 
                : MathF.Pow(2f, -10f * t) * MathF.Sin((t * 10f - 0.75f) * (2f * MathF.PI) / 3f) + 1f,
            EasingType.EaseOutBounce => EaseOutBounce(t),
            EasingType.EaseInBounce => 1f - EaseOutBounce(1f - t),
            _ => t
        };
    }
    
    private static float EaseOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;
        
        if (t < 1f / d1)
            return n1 * t * t;
        else if (t < 2f / d1)
            return n1 * (t -= 1.5f / d1) * t + 0.75f;
        else if (t < 2.5f / d1)
            return n1 * (t -= 2.25f / d1) * t + 0.9375f;
        else
            return n1 * (t -= 2.625f / d1) * t + 0.984375f;
    }
}

/// <summary>
/// Standard easing functions for animation timing.
/// </summary>
public enum EasingType
{
    /// <summary>No easing, constant speed.</summary>
    Linear,
    
    /// <summary>Smooth S-curve (Hermite interpolation).</summary>
    SmoothStep,
    
    /// <summary>Even smoother S-curve (Ken Perlin's improved version).</summary>
    SmootherStep,
    
    /// <summary>Accelerate from zero velocity.</summary>
    EaseInQuad,
    
    /// <summary>Decelerate to zero velocity.</summary>
    EaseOutQuad,
    
    /// <summary>Accelerate then decelerate.</summary>
    EaseInOutQuad,
    
    /// <summary>Cubic acceleration from zero.</summary>
    EaseInCubic,
    
    /// <summary>Cubic deceleration to zero.</summary>
    EaseOutCubic,
    
    /// <summary>Cubic acceleration then deceleration.</summary>
    EaseInOutCubic,
    
    /// <summary>Exponential acceleration from zero.</summary>
    EaseInExpo,
    
    /// <summary>Exponential deceleration to zero.</summary>
    EaseOutExpo,
    
    /// <summary>Exponential acceleration then deceleration.</summary>
    EaseInOutExpo,
    
    /// <summary>Overshoots then returns (anticipation).</summary>
    EaseInBack,
    
    /// <summary>Overshoots target then settles.</summary>
    EaseOutBack,
    
    /// <summary>Elastic snap from start.</summary>
    EaseInElastic,
    
    /// <summary>Elastic snap at end.</summary>
    EaseOutElastic,
    
    /// <summary>Bounces at start.</summary>
    EaseInBounce,
    
    /// <summary>Bounces at end.</summary>
    EaseOutBounce
}
