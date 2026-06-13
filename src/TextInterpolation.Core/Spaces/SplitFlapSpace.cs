namespace VL.TextInterpolation;

/// <summary>
/// Authentically simulates a mechanical split-flap (Solari) display.
/// 
/// Unlike AlphabeticSpace which takes the shortest path, SplitFlapSpace
/// only rotates in ONE direction through a fixed character drum, just like
/// the real mechanical displays found in train stations and airports.
/// 
/// <para>
/// Example: 'Z' → 'A' cycles FORWARD through the entire drum:
/// Z → 0 → 1 → ... → 9 → (blank) → A
/// </para>
/// 
/// <para>
/// This creates the authentic "long journey" effect where some transitions
/// take many more steps than others, building tension and drama.
/// </para>
/// </summary>
/// <param name="CharacterDrum">The sequence of characters on the drum. Defaults to classic Solari layout.</param>
/// <param name="IncludeBlank">Whether to include a blank flap in the sequence.</param>
/// <param name="CaseMode">How to handle letter case. Defaults to Uppercase (authentic).</param>
public sealed record SplitFlapSpace(
    string? CharacterDrum = null,
    bool IncludeBlank = true,
    SplitFlapCaseMode CaseMode = SplitFlapCaseMode.Uppercase
) : TextSpaceBase
{
    /// <summary>
    /// Classic Solari-style drum: blank, A-Z, 0-9
    /// </summary>
    public static readonly string ClassicDrum = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    
    /// <summary>
    /// Letters only: blank, A-Z
    /// </summary>
    public static readonly string LettersDrum = " ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    
    /// <summary>
    /// Alphanumeric with common punctuation (like modern Vestaboard)
    /// </summary>
    public static readonly string ExtendedDrum = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.!?-:/'\"@#$%&()";
    
    private string ActualDrum => CharacterDrum ?? (IncludeBlank ? ClassicDrum : ClassicDrum.TrimStart());
    
    /// <inheritdoc />
    public override string DisplayName => "Split-Flap";
    
    /// <inheritdoc />
    public override string Description => 
        "Authentic mechanical split-flap display - rotates forward only through a character drum.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "solari", "airport", "train", "retro", "mechanical", "drum" };
    
    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        int maxLength = Math.Max(from.Length, to.Length);
        var characters = new CharacterInfo[maxLength];
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            
            characters[i] = InterpolateCharacter(sourceChar, targetChar, progress, i);
        }
        
        return BuildResult(from, to, progress, characters);
    }
    
    private CharacterInfo InterpolateCharacter(char source, char target, float progress, int index)
    {
        // Normalize to uppercase for drum lookup
        char sourceUpper = char.ToUpperInvariant(source);
        char targetUpper = char.ToUpperInvariant(target);
        
        // Find positions in the drum
        int sourcePos = ActualDrum.IndexOf(sourceUpper);
        int targetPos = ActualDrum.IndexOf(targetUpper);
        
        // If character not in drum, use space position or snap
        if (sourcePos < 0) sourcePos = ActualDrum.IndexOf(' ');
        if (targetPos < 0) targetPos = ActualDrum.IndexOf(' ');
        
        // Handle case where neither is in drum
        if (sourcePos < 0 || targetPos < 0)
        {
            return progress < 0.5f
                ? new CharacterInfo(source, CharacterState.Source, progress, index, index)
                : CharacterInfo.FromTarget(target, index);
        }
        
        // Same character - no rotation needed
        if (sourcePos == targetPos)
        {
            char sameResult = ApplyCase(ActualDrum[targetPos], source, target, progress);
            return CharacterInfo.FromTarget(sameResult, index);
        }
        
        // Calculate forward distance (always positive, wraps around)
        int drumLength = ActualDrum.Length;
        int forwardDistance = (targetPos - sourcePos + drumLength) % drumLength;
        
        // Calculate current position based on progress
        int stepsToTake = (int)Math.Round(forwardDistance * progress);
        int currentPos = (sourcePos + stepsToTake) % drumLength;
        
        char currentChar = ActualDrum[currentPos];
        char resultChar = ApplyCase(currentChar, source, target, progress);
        
        var state = currentPos == targetPos 
            ? CharacterState.Target 
            : (currentPos == sourcePos ? CharacterState.Source : CharacterState.Intermediate);
        
        return new CharacterInfo(resultChar, state, progress, index, index);
    }
    
    private char ApplyCase(char c, char source, char target, float progress)
    {
        if (!char.IsLetter(c)) return c;
        
        return CaseMode switch
        {
            SplitFlapCaseMode.Uppercase => char.ToUpperInvariant(c),
            SplitFlapCaseMode.Lowercase => char.ToLowerInvariant(c),
            SplitFlapCaseMode.PreserveSource => char.IsLower(source) ? char.ToLowerInvariant(c) : c,
            SplitFlapCaseMode.PreserveTarget => char.IsLower(target) ? char.ToLowerInvariant(c) : c,
            SplitFlapCaseMode.Transition => progress < 0.5f 
                ? (char.IsLower(source) ? char.ToLowerInvariant(c) : c)
                : (char.IsLower(target) ? char.ToLowerInvariant(c) : c),
            _ => c
        };
    }
    
    /// <summary>
    /// Calculates how many "flaps" need to rotate for a given transition.
    /// Useful for timing animations or understanding the "journey length".
    /// </summary>
    public int CalculateFlaps(char from, char to)
    {
        char fromUpper = char.ToUpperInvariant(from);
        char toUpper = char.ToUpperInvariant(to);
        
        int fromPos = ActualDrum.IndexOf(fromUpper);
        int toPos = ActualDrum.IndexOf(toUpper);
        
        if (fromPos < 0 || toPos < 0) return 1;
        if (fromPos == toPos) return 0;
        
        return (toPos - fromPos + ActualDrum.Length) % ActualDrum.Length;
    }
    
    /// <summary>
    /// Calculates total flaps for a full string transition.
    /// The maximum across all positions determines the animation duration.
    /// </summary>
    public int CalculateTotalFlaps(string from, string to)
    {
        int maxLength = Math.Max(from.Length, to.Length);
        int maxFlaps = 0;
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            maxFlaps = Math.Max(maxFlaps, CalculateFlaps(sourceChar, targetChar));
        }
        
        return maxFlaps;
    }
}

/// <summary>
/// How SplitFlapSpace handles letter case.
/// </summary>
public enum SplitFlapCaseMode
{
    /// <summary>Always uppercase (authentic - real displays don't have lowercase).</summary>
    Uppercase,
    
    /// <summary>Always lowercase.</summary>
    Lowercase,
    
    /// <summary>Preserve the case of the source character throughout.</summary>
    PreserveSource,
    
    /// <summary>Use the case of the target character throughout.</summary>
    PreserveTarget,
    
    /// <summary>Transition from source case to target case at 50%.</summary>
    Transition
}
