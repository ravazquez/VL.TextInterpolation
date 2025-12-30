using System.Collections.Immutable;

namespace VL.TextInterpolation;

/// <summary>
/// Interpolates by moving alphabetically from source to target characters.
/// Similar to AsciiSpace but constrained to letters with case handling.
/// 
/// <para>
/// Example: 'a' → 'd' transitions through 'a' → 'b' → 'c' → 'd'
/// </para>
/// </summary>
/// <param name="PreserveCase">If true, maintains the case of the source character during transition.</param>
/// <param name="NonLetterBehavior">How to handle non-letter characters.</param>
public sealed record AlphabeticSpace(
    bool PreserveCase = true,
    NonLetterBehavior NonLetterBehavior = NonLetterBehavior.Snap
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Alphabetic";
    
    /// <inheritdoc />
    public override string Description => 
        "Transitions letters through the alphabet from source to target.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "alphabet", "letters", "abc", "linear" };
    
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
                characters[i] = CharacterInfo.FromTarget(targetChar, i);
                continue;
            }
            
            bool sourceIsLetter = char.IsLetter(sourceChar);
            bool targetIsLetter = char.IsLetter(targetChar);
            
            if (!sourceIsLetter && !targetIsLetter)
            {
                // Both are non-letters - handle according to behavior
                characters[i] = HandleNonLetter(sourceChar, targetChar, progress, i);
            }
            else if (!sourceIsLetter || !targetIsLetter)
            {
                // Mixed - one is letter, one isn't
                characters[i] = HandleMixed(sourceChar, targetChar, progress, i, sourceIsLetter);
            }
            else
            {
                // Both are letters - do alphabetic interpolation
                characters[i] = InterpolateLetter(sourceChar, targetChar, progress, i);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
    
    private CharacterInfo HandleNonLetter(char source, char target, float progress, int index)
    {
        return NonLetterBehavior switch
        {
            NonLetterBehavior.Snap => progress < 0.5f 
                ? new CharacterInfo(source, CharacterState.Source, progress, index, index)
                : CharacterInfo.FromTarget(target, index),
                
            NonLetterBehavior.Fade => progress < 0.5f
                ? new CharacterInfo(source, CharacterState.Transitioning, progress, index, index)
                : new CharacterInfo(target, CharacterState.Transitioning, progress, index, index),
                
            NonLetterBehavior.Hold => new CharacterInfo(source, CharacterState.Source, 0f, index, -1),
            
            _ => CharacterInfo.FromTarget(target, index)
        };
    }
    
    private CharacterInfo HandleMixed(char source, char target, float progress, int index, bool sourceIsLetter)
    {
        if (sourceIsLetter)
        {
            // Letter → Non-letter: fade out letter, then show non-letter
            if (progress < 0.5f)
            {
                // Still showing letter, perhaps cycle toward 'a' or 'z'
                return new CharacterInfo(source, CharacterState.Transitioning, progress, index, index);
            }
            else
            {
                return new CharacterInfo(target, CharacterState.Transitioning, progress, index, index);
            }
        }
        else
        {
            // Non-letter → Letter: show non-letter, then fade in letter
            if (progress < 0.5f)
            {
                return new CharacterInfo(source, CharacterState.Transitioning, progress, index, index);
            }
            else
            {
                return new CharacterInfo(target, CharacterState.Transitioning, progress, index, index);
            }
        }
    }
    
    private CharacterInfo InterpolateLetter(char source, char target, float progress, int index)
    {
        // Normalize to lowercase for calculation
        char sourceLower = char.ToLowerInvariant(source);
        char targetLower = char.ToLowerInvariant(target);
        
        int sourceVal = sourceLower - 'a';
        int targetVal = targetLower - 'a';
        
        // Linear interpolation
        int currentVal = sourceVal + (int)Math.Round((targetVal - sourceVal) * progress);
        currentVal = Math.Clamp(currentVal, 0, 25);
        
        char resultLower = (char)('a' + currentVal);
        
        // Handle case
        char result;
        if (PreserveCase)
        {
            // Preserve the case of the source character
            result = char.IsUpper(source) ? char.ToUpperInvariant(resultLower) : resultLower;
        }
        else
        {
            // Transition case along with the letter
            bool shouldBeUpper = progress < 0.5f ? char.IsUpper(source) : char.IsUpper(target);
            result = shouldBeUpper ? char.ToUpperInvariant(resultLower) : resultLower;
        }
        
        var state = result == target 
            ? CharacterState.Target 
            : (result == source ? CharacterState.Source : CharacterState.Intermediate);
        
        return new CharacterInfo(result, state, progress, index, index);
    }
}

/// <summary>
/// Defines how non-letter characters are handled during alphabetic interpolation.
/// </summary>
public enum NonLetterBehavior
{
    /// <summary>Snap to target at 50% progress.</summary>
    Snap,
    
    /// <summary>Mark as transitioning throughout.</summary>
    Fade,
    
    /// <summary>Hold source value (never transition).</summary>
    Hold
}
