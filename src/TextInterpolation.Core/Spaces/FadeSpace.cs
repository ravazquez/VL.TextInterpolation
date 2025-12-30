namespace VL.TextInterpolation;

/// <summary>
/// Crossfades between source and target by blending character visibility.
/// Characters transition from source to target based on their position and progress.
/// 
/// <para>
/// Unlike shuffle, this creates a smooth "dissolve" effect where characters
/// flip from source to target as a wave moves across the text.
/// </para>
/// </summary>
/// <param name="Direction">Direction of the fade wave.</param>
/// <param name="Softness">How gradual the transition edge is (0 = hard, 1 = very soft).</param>
public sealed record FadeSpace(
    FadeDirection Direction = FadeDirection.LeftToRight,
    float Softness = 0.3f
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Fade";
    
    /// <inheritdoc />
    public override string Description => 
        "Crossfades characters from source to target with a sweeping wave effect.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "fade", "crossfade", "dissolve", "wave", "sweep" };

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        int maxLength = Math.Max(from.Length, to.Length);
        var characters = new CharacterInfo[maxLength];
        
        float softness = Math.Clamp(Softness, 0.01f, 1f);
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            
            // Calculate normalized position based on direction
            float position = GetNormalizedPosition(i, maxLength);
            
            // Calculate local threshold - when does this character flip?
            // With softness, there's a gradient around the threshold
            float threshold = position;
            
            // Expand progress range to account for softness
            // At progress=0, even position=0 should still be source
            // At progress=1, even position=1 should be target
            float expandedProgress = (progress - 0f) * (1f + softness) - (softness * position);
            float localProgress = Math.Clamp((expandedProgress - threshold + softness) / (softness * 2f), 0f, 1f);
            
            if (localProgress <= 0f)
            {
                characters[i] = new CharacterInfo(sourceChar, CharacterState.Source, 0f, i, i);
            }
            else if (localProgress >= 1f)
            {
                characters[i] = CharacterInfo.FromTarget(targetChar, i);
            }
            else
            {
                // In transition - show target but mark as transitioning
                // (Could be extended to show intermediate characters)
                char displayChar = localProgress > 0.5f ? targetChar : sourceChar;
                characters[i] = new CharacterInfo(displayChar, CharacterState.Transitioning, localProgress, i, i);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
    
    private float GetNormalizedPosition(int index, int length)
    {
        if (length <= 1) return 0.5f;
        
        float pos = (float)index / (length - 1);
        
        return Direction switch
        {
            FadeDirection.LeftToRight => pos,
            FadeDirection.RightToLeft => 1f - pos,
            FadeDirection.Center => Math.Abs(pos - 0.5f) * 2f, // 0 at center, 1 at edges
            FadeDirection.Edges => 1f - Math.Abs(pos - 0.5f) * 2f, // 1 at center, 0 at edges
            _ => pos
        };
    }
}

/// <summary>
/// Direction of the fade wave effect.
/// </summary>
public enum FadeDirection
{
    /// <summary>Fade sweeps from left to right.</summary>
    LeftToRight,
    
    /// <summary>Fade sweeps from right to left.</summary>
    RightToLeft,
    
    /// <summary>Fade starts at center and moves outward.</summary>
    Center,
    
    /// <summary>Fade starts at edges and moves inward.</summary>
    Edges
}
