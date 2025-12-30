namespace VL.TextInterpolation;

/// <summary>
/// Simulates a typewriter effect: erases source character by character, 
/// then types target character by character.
/// 
/// <para>
/// At progress 0.5, the text is fully erased (empty or cursor only).
/// First half: source shrinks from right. Second half: target grows from left.
/// </para>
/// </summary>
/// <param name="CursorChar">Character to show as cursor (null for none).</param>
/// <param name="EraseToEmpty">If true, erases to empty. If false, leaves spaces.</param>
public sealed record TypewriterSpace(
    char? CursorChar = '|',
    bool EraseToEmpty = true
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Typewriter";
    
    /// <inheritdoc />
    public override string Description => 
        "Erases source text then types target text, like a typewriter.";
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "typewriter", "typing", "erase", "delete", "terminal" };

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        var characters = new List<CharacterInfo>();
        
        if (progress < 0.5f)
        {
            // First half: erasing source (right to left)
            float eraseProgress = progress * 2f; // 0 to 1 during first half
            int charsToShow = (int)Math.Ceiling(from.Length * (1f - eraseProgress));
            
            for (int i = 0; i < charsToShow; i++)
            {
                characters.Add(new CharacterInfo(from[i], CharacterState.Source, eraseProgress, i, -1));
            }
            
            // Add cursor at end
            if (CursorChar.HasValue && charsToShow < from.Length)
            {
                characters.Add(CharacterInfo.Intermediate(CursorChar.Value, eraseProgress));
            }
        }
        else
        {
            // Second half: typing target (left to right)
            float typeProgress = (progress - 0.5f) * 2f; // 0 to 1 during second half
            int charsToShow = (int)Math.Floor(to.Length * typeProgress);
            
            for (int i = 0; i < charsToShow; i++)
            {
                characters.Add(CharacterInfo.FromTarget(to[i], i));
            }
            
            // Add cursor at end
            if (CursorChar.HasValue && charsToShow < to.Length)
            {
                characters.Add(CharacterInfo.Intermediate(CursorChar.Value, typeProgress));
            }
        }
        
        return BuildResult(from, to, progress, characters.ToArray());
    }
}
