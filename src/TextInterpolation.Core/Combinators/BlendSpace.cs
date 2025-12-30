namespace VL.TextInterpolation;

/// <summary>
/// Blends between two spaces based on a blend factor.
/// 
/// <para>
/// At blend=0, uses only SpaceA. At blend=1, uses only SpaceB.
/// In between, characters are assigned to either space based on their position
/// and the blend factor.
/// </para>
/// </summary>
/// <param name="SpaceA">First space (blend = 0).</param>
/// <param name="SpaceB">Second space (blend = 1).</param>
/// <param name="Blend">Blend factor from 0 to 1.</param>
/// <param name="BlendMode">How to blend between the spaces.</param>
public sealed record BlendSpace(
    ITextSpace SpaceA,
    ITextSpace SpaceB,
    float Blend = 0.5f,
    SpaceBlendMode BlendMode = SpaceBlendMode.Interleave
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Blend";
    
    /// <inheritdoc />
    public override string Description => 
        $"Blends {SpaceA.DisplayName} with {SpaceB.DisplayName}.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "blend", "mix", "combine", "hybrid" };

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        // Get results from both spaces
        var resultA = SpaceA.Interpolate(from, to, progress);
        var resultB = SpaceB.Interpolate(from, to, progress);
        
        int maxLength = Math.Max(resultA.Text.Length, resultB.Text.Length);
        var characters = new CharacterInfo[maxLength];
        
        float blend = Math.Clamp(Blend, 0f, 1f);
        
        for (int i = 0; i < maxLength; i++)
        {
            bool useB = BlendMode switch
            {
                SpaceBlendMode.Interleave => ShouldUseB_Interleave(i, maxLength, blend),
                SpaceBlendMode.Random => ShouldUseB_Random(i, blend),
                SpaceBlendMode.LeftRight => ShouldUseB_LeftRight(i, maxLength, blend),
                SpaceBlendMode.Threshold => blend > 0.5f,
                _ => blend > 0.5f
            };
            
            if (useB && i < resultB.Characters.Length)
            {
                characters[i] = resultB.Characters[i];
            }
            else if (i < resultA.Characters.Length)
            {
                characters[i] = resultA.Characters[i];
            }
            else
            {
                // Fallback
                char c = i < resultB.Text.Length ? resultB.Text[i] : ' ';
                characters[i] = CharacterInfo.Intermediate(c, progress);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
    
    private static bool ShouldUseB_Interleave(int index, int length, float blend)
    {
        // Interleave: every Nth character uses B based on blend
        // At blend=0.5, every other character
        if (blend <= 0) return false;
        if (blend >= 1) return true;
        
        int period = Math.Max(1, (int)(1f / blend));
        return index % period == 0;
    }
    
    private static bool ShouldUseB_Random(int index, float blend)
    {
        // Deterministic "random" based on index
        var random = new Random(index * 12345);
        return random.NextDouble() < blend;
    }
    
    private static bool ShouldUseB_LeftRight(int index, int length, float blend)
    {
        // Left side uses A, right side uses B
        if (length <= 1) return blend > 0.5f;
        float position = (float)index / (length - 1);
        return position >= (1f - blend);
    }
}

/// <summary>
/// How to blend between two spaces.
/// </summary>
public enum SpaceBlendMode
{
    /// <summary>Interleave characters from each space based on blend ratio.</summary>
    Interleave,
    
    /// <summary>Randomly assign each character to a space based on blend probability.</summary>
    Random,
    
    /// <summary>Left portion uses SpaceA, right portion uses SpaceB.</summary>
    LeftRight,
    
    /// <summary>Simple threshold - all A below 0.5, all B above.</summary>
    Threshold
}
