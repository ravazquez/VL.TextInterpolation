using System.Collections.Immutable;

namespace VL.TextInterpolation;

/// <summary>
/// Interpolates by cycling through ASCII character ranges.
/// Characters transition by moving through the ASCII table from source to target.
/// 
/// <para>
/// Example: 'a' → 'd' at progress 0.33 might show 'b'
/// </para>
/// </summary>
/// <param name="RangeStart">Start of the ASCII range to cycle through (default: 32, space).</param>
/// <param name="RangeEnd">End of the ASCII range to cycle through (default: 126, tilde).</param>
/// <param name="WrapAround">If true, cycles wrap around the range. If false, takes shortest path.</param>
public sealed record AsciiSpace(
    char RangeStart = ' ',
    char RangeEnd = '~',
    bool WrapAround = false
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "ASCII Cycle";
    
    /// <inheritdoc />
    public override string Description => 
        "Transitions characters by cycling through ASCII values between source and target.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => new[] { "ascii", "cycle", "typewriter", "retro" };

    /// <summary>
    /// Creates a new AsciiSpace with modified range.
    /// </summary>
    public AsciiSpace WithRange(char start, char end) => this with { RangeStart = start, RangeEnd = end };
    
    /// <summary>
    /// Creates an AsciiSpace limited to uppercase letters.
    /// </summary>
    public static AsciiSpace Uppercase => new('A', 'Z');
    
    /// <summary>
    /// Creates an AsciiSpace limited to lowercase letters.
    /// </summary>
    public static AsciiSpace Lowercase => new('a', 'z');
    
    /// <summary>
    /// Creates an AsciiSpace limited to digits.
    /// </summary>
    public static AsciiSpace Digits => new('0', '9');
    
    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        int maxLength = Math.Max(from.Length, to.Length);
        var characters = new CharacterInfo[maxLength];
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            
            if (sourceChar == targetChar)
            {
                // No transition needed
                characters[i] = CharacterInfo.FromTarget(targetChar, i);
            }
            else
            {
                char interpolated = InterpolateChar(sourceChar, targetChar, progress);
                var state = interpolated == targetChar 
                    ? CharacterState.Target 
                    : (interpolated == sourceChar ? CharacterState.Source : CharacterState.Intermediate);
                
                characters[i] = new CharacterInfo(
                    interpolated, 
                    state, 
                    progress,
                    i < from.Length ? i : -1,
                    i < to.Length ? i : -1);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
    
    private char InterpolateChar(char source, char target, float progress)
    {
        // Clamp to range
        int rangeSize = RangeEnd - RangeStart + 1;
        
        int sourceVal = ClampToRange(source);
        int targetVal = ClampToRange(target);
        
        if (WrapAround)
        {
            // Find shortest path around the range (like hue interpolation)
            int directDistance = targetVal - sourceVal;
            int wrapDistance = directDistance > 0 
                ? directDistance - rangeSize 
                : directDistance + rangeSize;
            
            int distance = Math.Abs(directDistance) <= Math.Abs(wrapDistance) 
                ? directDistance 
                : wrapDistance;
            
            int result = sourceVal + (int)(distance * progress);
            
            // Wrap around
            while (result < RangeStart) result += rangeSize;
            while (result > RangeEnd) result -= rangeSize;
            
            return (char)result;
        }
        else
        {
            // Direct linear interpolation
            int result = sourceVal + (int)((targetVal - sourceVal) * progress);
            return (char)Math.Clamp(result, RangeStart, RangeEnd);
        }
    }
    
    private int ClampToRange(char c)
    {
        if (c < RangeStart) return RangeStart;
        if (c > RangeEnd) return RangeEnd;
        return c;
    }
}
