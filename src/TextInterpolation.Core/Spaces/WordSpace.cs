namespace VL.TextInterpolation;

/// <summary>
/// Interpolates at the word level rather than character level.
/// Words transition as atomic units using an inner character-level space.
/// 
/// <para>
/// Each word has its own activation/settle timing, and transitions using
/// the provided inner space to animate between the source and target words.
/// </para>
/// </summary>
/// <param name="InnerSpace">Space to use for individual word transitions.</param>
/// <param name="WordOrder">Order in which words transition.</param>
/// <param name="Spread">How spread out the word transitions are (0 = simultaneous, 1 = fully staggered).</param>
/// <param name="WordSeparators">Characters that separate words.</param>
public sealed record WordSpace(
    ITextSpace? InnerSpace = null,
    SettleOrder WordOrder = SettleOrder.Sequential,
    float Spread = 0.7f,
    string WordSeparators = " \t\n"
) : TextSpaceBase
{
    /// <inheritdoc />
    public override string DisplayName => "Word";
    
    /// <inheritdoc />
    public override string Description => 
        "Interpolates word by word, with each word transitioning as a unit.";
    
    /// <inheritdoc />
    public override Granularity Granularity => Granularity.Word;
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "word", "words", "token", "phrase" };

    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        var space = InnerSpace ?? TextSpaces.Default;
        
        // Parse words from both strings
        var fromWords = ParseWords(from);
        var toWords = ParseWords(to);
        
        int maxWords = Math.Max(fromWords.Count, toWords.Count);
        if (maxWords == 0)
            return InterpolationResult.FromTarget(from, to, DisplayName);
        
        // Calculate timing for each word
        var (activationTimes, settleTimes) = CalculateWordTimings(maxWords);
        
        var resultParts = new List<string>();
        var allCharacters = new List<CharacterInfo>();
        
        for (int w = 0; w < maxWords; w++)
        {
            string fromWord = w < fromWords.Count ? fromWords[w].Text : "";
            string toWord = w < toWords.Count ? toWords[w].Text : "";
            string separator = GetSeparator(w, fromWords, toWords);
            
            float activation = activationTimes[w];
            float settle = settleTimes[w];
            
            string wordResult;
            IEnumerable<CharacterInfo> wordChars;
            
            if (progress >= settle)
            {
                // Word has fully transitioned to target
                wordResult = toWord;
                wordChars = toWord.Select((c, i) => CharacterInfo.FromTarget(c, i));
            }
            else if (progress <= activation)
            {
                // Word is still at source
                wordResult = fromWord;
                wordChars = fromWord.Select((c, i) => new CharacterInfo(c, CharacterState.Source, 0f, i, -1));
            }
            else
            {
                // Word is transitioning - use inner space
                float localProgress = (progress - activation) / (settle - activation);
                var innerResult = space.Interpolate(fromWord, toWord, localProgress);
                wordResult = innerResult.Text;
                wordChars = innerResult.Characters;
            }
            
            resultParts.Add(wordResult);
            if (w < maxWords - 1)
                resultParts.Add(separator);
            
            allCharacters.AddRange(wordChars);
            if (w < maxWords - 1)
                allCharacters.Add(new CharacterInfo(separator.FirstOrDefault(' '), CharacterState.Whitespace, progress));
        }
        
        string finalText = string.Join("", resultParts);
        return new InterpolationResult(
            finalText,
            progress,
            allCharacters.ToImmutableArray(),
            from,
            to,
            DisplayName
        );
    }
    
    private List<WordToken> ParseWords(string text)
    {
        var words = new List<WordToken>();
        var currentWord = new System.Text.StringBuilder();
        int startIndex = 0;
        
        for (int i = 0; i <= text.Length; i++)
        {
            bool isSeparator = i == text.Length || WordSeparators.Contains(text[i]);
            
            if (isSeparator)
            {
                if (currentWord.Length > 0)
                {
                    words.Add(new WordToken(currentWord.ToString(), startIndex));
                    currentWord.Clear();
                }
                startIndex = i + 1;
            }
            else
            {
                if (currentWord.Length == 0)
                    startIndex = i;
                currentWord.Append(text[i]);
            }
        }
        
        return words;
    }
    
    private (float[] activationTimes, float[] settleTimes) CalculateWordTimings(int wordCount)
    {
        var activationTimes = new float[wordCount];
        var settleTimes = new float[wordCount];
        var random = new Random(42); // Fixed seed for reproducibility
        
        float spread = Math.Clamp(Spread, 0f, 1f);
        float transitionDuration = 0.4f; // Each word takes 40% of its window to transition
        
        for (int i = 0; i < wordCount; i++)
        {
            float basePosition = WordOrder switch
            {
                SettleOrder.Sequential => wordCount == 1 ? 0.5f : (float)i / (wordCount - 1),
                SettleOrder.ReverseSequential => wordCount == 1 ? 0.5f : (float)(wordCount - 1 - i) / (wordCount - 1),
                SettleOrder.Random => (float)random.NextDouble(),
                SettleOrder.Simultaneous => 0.5f,
                SettleOrder.OutsideIn => wordCount == 1 ? 0.5f : (float)Math.Min(i, wordCount - 1 - i) / ((wordCount - 1) / 2f),
                SettleOrder.InsideOut => wordCount == 1 ? 0.5f : 1f - (float)Math.Min(i, wordCount - 1 - i) / ((wordCount - 1) / 2f),
                _ => 0.5f
            };
            
            float position = 0.5f + (basePosition - 0.5f) * spread;
            
            // Calculate windows ensuring they fit in 0-1 range
            float windowSize = transitionDuration * (1f - spread * 0.5f);
            activationTimes[i] = Math.Max(0f, position * (1f - windowSize));
            settleTimes[i] = Math.Min(1f, activationTimes[i] + windowSize);
        }
        
        return (activationTimes, settleTimes);
    }
    
    private static string GetSeparator(int index, List<WordToken> fromWords, List<WordToken> toWords)
    {
        // Try to preserve separator from source, fall back to space
        return " ";
    }
    
    private readonly record struct WordToken(string Text, int StartIndex);
}
