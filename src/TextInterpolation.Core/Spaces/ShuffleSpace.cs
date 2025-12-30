using System.Collections.Immutable;

namespace VL.TextInterpolation;

/// <summary>
/// Interpolates by randomly shuffling through characters before settling on target.
/// Creates a "scramble" or "slot machine" effect.
/// 
/// <para>
/// Each character has three phases:
/// 1. Hold source character until activation
/// 2. Shuffle through random characters
/// 3. Lock to target character
/// </para>
/// </summary>
/// <param name="Seed">Random seed for reproducible shuffling.</param>
/// <param name="CharacterPool">Pool of characters to shuffle through. If null, uses source+target chars.</param>
/// <param name="SettleOrder">How characters settle: Sequential (left to right), Random, or Simultaneous.</param>
/// <param name="SettleSpread">How spread out the settling is (0 = all at once, 1 = fully staggered).</param>
/// <param name="ShuffleDuration">How long each character shuffles (0-1, fraction of its available time).</param>
public sealed record ShuffleSpace(
    int Seed = 0,
    string? CharacterPool = null,
    SettleOrder SettleOrder = SettleOrder.Sequential,
    float SettleSpread = 0.7f,
    float ShuffleDuration = 0.5f
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Shuffle";
    
    /// <inheritdoc />
    public override string Description => 
        "Scrambles characters randomly before settling into target values, like a slot machine.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "shuffle", "scramble", "random", "slot", "glitch" };
    
    /// <summary>
    /// Creates a ShuffleSpace with a specific seed.
    /// </summary>
    public ShuffleSpace WithSeed(int seed) => this with { Seed = seed };
    
    /// <summary>
    /// Creates a ShuffleSpace with a custom character pool.
    /// </summary>
    public ShuffleSpace WithPool(string pool) => this with { CharacterPool = pool };
    
    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        int maxLength = Math.Max(from.Length, to.Length);
        var characters = new CharacterInfo[maxLength];
        
        // Build character pool
        string pool = CharacterPool ?? BuildDefaultPool(from, to);
        if (pool.Length == 0) pool = "abcdefghijklmnopqrstuvwxyz";
        
        // Calculate per-character timing windows
        var (activationTimes, settleTimes) = CalculateTimingWindows(maxLength);
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            
            float activationTime = activationTimes[i];
            float settleTime = settleTimes[i];
            
            if (progress >= settleTime)
            {
                // Phase 3: Locked to target
                characters[i] = CharacterInfo.FromTarget(targetChar, i);
            }
            else if (progress < activationTime)
            {
                // Phase 1: Still showing source
                characters[i] = new CharacterInfo(sourceChar, CharacterState.Source, 0f, i, i);
            }
            else
            {
                // Phase 2: Shuffling
                float shuffleProgress = (progress - activationTime) / (settleTime - activationTime);
                
                // Create position-specific random for reproducibility
                var posRandom = new Random(Seed ^ (i * 31337));
                
                // Cycle through pool characters based on progress for animation effect
                int baseIndex = posRandom.Next(pool.Length);
                int cycleSpeed = 10 + posRandom.Next(20); // Vary speed per character
                int cycleOffset = (int)(shuffleProgress * cycleSpeed) % pool.Length;
                char shuffledChar = pool[(baseIndex + cycleOffset) % pool.Length];
                
                characters[i] = CharacterInfo.Intermediate(shuffledChar, shuffleProgress);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
    
    /// <summary>
    /// Calculates when each character activates (starts shuffling) and settles (locks to target).
    /// </summary>
    private (float[] activationTimes, float[] settleTimes) CalculateTimingWindows(int length)
    {
        if (length == 0) return (Array.Empty<float>(), Array.Empty<float>());
        
        var activationTimes = new float[length];
        var settleTimes = new float[length];
        var random = new Random(Seed);
        
        // Clamp parameters
        float spread = Math.Clamp(SettleSpread, 0f, 1f);
        float shuffleDur = Math.Clamp(ShuffleDuration, 0.1f, 0.9f);
        
        for (int i = 0; i < length; i++)
        {
            // Calculate base position (0-1) based on settle order
            float basePosition = SettleOrder switch
            {
                SettleOrder.Sequential => length == 1 ? 0.5f : (float)i / (length - 1),
                SettleOrder.ReverseSequential => length == 1 ? 0.5f : (float)(length - 1 - i) / (length - 1),
                SettleOrder.Random => (float)random.NextDouble(),
                SettleOrder.Simultaneous => 0.5f,
                SettleOrder.OutsideIn => length == 1 ? 0.5f : (float)Math.Min(i, length - 1 - i) / ((length - 1) / 2f),
                SettleOrder.InsideOut => length == 1 ? 0.5f : 1f - (float)Math.Min(i, length - 1 - i) / ((length - 1) / 2f),
                _ => 0.5f
            };
            
            // With spread=1: positions spread from 0 to 1
            // With spread=0: all positions are 0.5 (simultaneous)
            float position = 0.5f + (basePosition - 0.5f) * spread;
            
            // Calculate the time window this character has
            // Early characters (position ~0) should settle early
            // Late characters (position ~1) should settle late
            
            // settleTime: when this character locks to target
            // Range from shuffleDur (earliest) to 1.0 (latest)
            settleTimes[i] = shuffleDur + position * (1f - shuffleDur);
            
            // activationTime: when this character starts shuffling
            // Should be settleTime - shuffleDur, but scaled so earliest can start near 0
            activationTimes[i] = position * (1f - shuffleDur);
        }
        
        return (activationTimes, settleTimes);
    }
    
    private static string BuildDefaultPool(string from, string to)
    {
        var chars = new HashSet<char>();
        foreach (char c in from) chars.Add(c);
        foreach (char c in to) chars.Add(c);
        chars.Remove(' '); // Usually don't want spaces in shuffle
        
        if (chars.Count < 5)
        {
            // Add some variety if pool is too small
            for (char c = 'a'; c <= 'z'; c++) chars.Add(c);
        }
        
        return new string(chars.ToArray());
    }
}

/// <summary>
/// Defines the order in which characters settle during shuffle interpolation.
/// </summary>
public enum SettleOrder
{
    /// <summary>Characters settle left to right.</summary>
    Sequential,
    
    /// <summary>Characters settle right to left.</summary>
    ReverseSequential,
    
    /// <summary>Characters settle in random order.</summary>
    Random,
    
    /// <summary>All characters settle at the same time.</summary>
    Simultaneous,
    
    /// <summary>Outer characters settle first, moving inward.</summary>
    OutsideIn,
    
    /// <summary>Center characters settle first, moving outward.</summary>
    InsideOut
}
