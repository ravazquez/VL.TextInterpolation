namespace VL.TextInterpolation;

/// <summary>
/// Applies a sine wave distortion that morphs characters based on wave position.
/// Creates a "ripple" or "wave" effect across the text.
/// 
/// <para>
/// Characters near wave peaks show target, valleys show source.
/// The wave travels across the text as progress increases.
/// </para>
/// </summary>
/// <param name="Frequency">Number of wave cycles across the text.</param>
/// <param name="WaveOffset">Phase offset of the wave (0-1).</param>
/// <param name="UseAsciiTransition">If true, uses ASCII cycling during transition. If false, hard switch.</param>
public sealed record WaveSpace(
    float Frequency = 2f,
    float WaveOffset = 0f,
    bool UseAsciiTransition = false
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Wave";
    
    /// <inheritdoc />
    public override string Description => 
        "Morphs text with a traveling sine wave - peaks show target, valleys show source.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "wave", "sine", "ripple", "oscillate", "morph" };

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        int maxLength = Math.Max(from.Length, to.Length);
        var characters = new CharacterInfo[maxLength];
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            
            // Calculate wave value at this position
            float normalizedPos = maxLength <= 1 ? 0f : (float)i / (maxLength - 1);
            
            // Wave travels from left to right as progress increases
            // At progress=0, wave is "behind" the text (all source)
            // At progress=1, wave has passed (all target)
            float waveInput = (normalizedPos * Frequency + WaveOffset) * MathF.PI * 2f;
            float wavePhase = progress * MathF.PI * (1f + Frequency); // Wave travels across
            
            // Sine wave: -1 to 1, shifted to 0-1
            float waveValue = (MathF.Sin(waveInput - wavePhase) + 1f) / 2f;
            
            // Combine wave with progress to ensure we reach target at end
            // localProgress: 0 = source, 1 = target
            float localProgress = Math.Clamp(progress * 2f - 1f + waveValue, 0f, 1f);
            
            if (localProgress <= 0.01f)
            {
                characters[i] = new CharacterInfo(sourceChar, CharacterState.Source, 0f, i, i);
            }
            else if (localProgress >= 0.99f)
            {
                characters[i] = CharacterInfo.FromTarget(targetChar, i);
            }
            else
            {
                char displayChar;
                if (UseAsciiTransition && sourceChar != targetChar)
                {
                    // Interpolate through ASCII values
                    int charValue = (int)(sourceChar + (targetChar - sourceChar) * localProgress);
                    displayChar = (char)Math.Clamp(charValue, 32, 126);
                }
                else
                {
                    // Hard switch at 50%
                    displayChar = localProgress > 0.5f ? targetChar : sourceChar;
                }
                
                characters[i] = new CharacterInfo(displayChar, CharacterState.Transitioning, localProgress, i, i);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
}
