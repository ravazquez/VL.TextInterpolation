using System.Collections.Immutable;

namespace VL.TextInterpolation;

/// <summary>
/// The simplest interpolation: snaps from source to target at a threshold.
/// Useful as a baseline or for hard cuts.
/// 
/// <para>
/// This is the "no interpolation" interpolation - it just switches at the threshold.
/// </para>
/// </summary>
/// <param name="Threshold">Progress value at which to switch (default: 0.5).</param>
public sealed record DirectSpace(
    float Threshold = 0.5f
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Direct";
    
    /// <inheritdoc />
    public override string Description => 
        "Snaps directly from source to target at the threshold progress value.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "direct", "snap", "cut", "instant", "step" };
    
    /// <summary>
    /// Creates a DirectSpace that switches at the start (progress > 0).
    /// </summary>
    public static DirectSpace Immediate => new(0f);
    
    /// <summary>
    /// Creates a DirectSpace that switches at the very end (progress >= 1).
    /// </summary>
    public static DirectSpace AtEnd => new(1f);
    
    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        // Since base class handles progress <= 0 and >= 1, we only get called in between
        if (progress >= Threshold)
        {
            return InterpolationResult.FromTarget(from, to, DisplayName);
        }
        else
        {
            return InterpolationResult.FromSource(from, to, DisplayName);
        }
    }
}
