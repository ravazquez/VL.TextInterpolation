namespace VL.TextInterpolation;

/// <summary>
/// Placeholder for word ladder interpolation.
/// Transitions through valid dictionary words, changing one letter at a time.
/// 
/// <para>
/// Example: "cat" → "cot" → "cog" → "dog"
/// </para>
/// 
/// <remarks>
/// Full implementation requires a dictionary/word list.
/// This placeholder uses a simple character-by-character fallback.
/// </remarks>
/// </summary>
/// <param name="Dictionary">Word list to use for finding valid intermediate words.</param>
/// <param name="MaxSteps">Maximum number of intermediate words to generate.</param>
public sealed record WordLadderSpace(
    IReadOnlySet<string>? Dictionary = null,
    int MaxSteps = 10
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Word Ladder";
    
    /// <inheritdoc />
    public override string Description => 
        "Transitions through valid dictionary words, changing one letter at a time.";
    
    /// <inheritdoc />
    public override Granularity Granularity => Granularity.Word;
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "wordladder", "dictionary", "valid", "lexicon", "puzzle" };

    /// <summary>
    /// Creates a WordLadderSpace with a dictionary from a collection of words.
    /// </summary>
    public static WordLadderSpace WithDictionary(IEnumerable<string> words) =>
        new(words.ToHashSet(StringComparer.OrdinalIgnoreCase));

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        // If we have a dictionary, try to find a word ladder
        if (Dictionary != null && Dictionary.Count > 0)
        {
            var ladder = FindWordLadder(from.ToLowerInvariant(), to.ToLowerInvariant());
            if (ladder.Count > 0)
            {
                return InterpolateAlongLadder(from, to, progress, ladder);
            }
        }
        
        // Fallback: use alphabetic interpolation character by character
        // This maintains the "valid looking" aesthetic even without a dictionary
        return FallbackInterpolate(from, to, progress);
    }
    
    private List<string> FindWordLadder(string from, string to)
    {
        if (Dictionary == null || from.Length != to.Length)
            return new List<string>();
        
        // BFS to find shortest path
        var queue = new Queue<List<string>>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
        
        queue.Enqueue(new List<string> { from });
        
        while (queue.Count > 0 && queue.Peek().Count < MaxSteps)
        {
            var path = queue.Dequeue();
            var current = path[^1];
            
            if (current.Equals(to, StringComparison.OrdinalIgnoreCase))
                return path;
            
            // Try changing each character
            foreach (var neighbor in GetNeighbors(current))
            {
                if (!visited.Contains(neighbor) && Dictionary.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    var newPath = new List<string>(path) { neighbor };
                    queue.Enqueue(newPath);
                }
            }
        }
        
        return new List<string>(); // No path found
    }
    
    private static IEnumerable<string> GetNeighbors(string word)
    {
        var chars = word.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            char original = chars[i];
            for (char c = 'a'; c <= 'z'; c++)
            {
                if (c != original)
                {
                    chars[i] = c;
                    yield return new string(chars);
                }
            }
            chars[i] = original;
        }
    }
    
    private InterpolationResult InterpolateAlongLadder(string from, string to, float progress, List<string> ladder)
    {
        if (ladder.Count == 1)
            return InterpolationResult.FromTarget(from, to, DisplayName);
        
        // Map progress to ladder position
        float ladderPos = progress * (ladder.Count - 1);
        int index = Math.Min((int)ladderPos, ladder.Count - 2);
        float localProgress = ladderPos - index;
        
        string currentWord = ladder[index];
        string nextWord = ladder[Math.Min(index + 1, ladder.Count - 1)];
        
        // Simple blend between adjacent ladder words
        var characters = new CharacterInfo[currentWord.Length];
        for (int i = 0; i < currentWord.Length; i++)
        {
            char current = i < currentWord.Length ? currentWord[i] : ' ';
            char next = i < nextWord.Length ? nextWord[i] : ' ';
            
            if (current == next || localProgress < 0.5f)
            {
                characters[i] = new CharacterInfo(current, 
                    current == next ? CharacterState.Target : CharacterState.Transitioning, 
                    progress, i, i);
            }
            else
            {
                characters[i] = new CharacterInfo(next, CharacterState.Transitioning, progress, i, i);
            }
        }
        
        string text = new string(characters.Select(c => c.Character).ToArray());
        return new InterpolationResult(text, progress, characters.ToImmutableArray(), from, to, DisplayName);
    }
    
    private InterpolationResult FallbackInterpolate(string from, string to, float progress)
    {
        // Use alphabetic-style interpolation as fallback
        int maxLength = Math.Max(from.Length, to.Length);
        var characters = new CharacterInfo[maxLength];
        
        for (int i = 0; i < maxLength; i++)
        {
            char sourceChar = i < from.Length ? from[i] : ' ';
            char targetChar = i < to.Length ? to[i] : ' ';
            
            if (sourceChar == targetChar)
            {
                characters[i] = CharacterInfo.FromTarget(targetChar, i);
            }
            else if (char.IsLetter(sourceChar) && char.IsLetter(targetChar))
            {
                // Alphabetic transition
                char sLower = char.ToLowerInvariant(sourceChar);
                char tLower = char.ToLowerInvariant(targetChar);
                int result = sLower + (int)((tLower - sLower) * progress);
                char resultChar = char.IsUpper(sourceChar) ? char.ToUpperInvariant((char)result) : (char)result;
                characters[i] = new CharacterInfo(resultChar, CharacterState.Transitioning, progress, i, i);
            }
            else
            {
                char display = progress > 0.5f ? targetChar : sourceChar;
                characters[i] = new CharacterInfo(display, CharacterState.Transitioning, progress, i, i);
            }
        }
        
        return BuildResult(from, to, progress, characters);
    }
}
