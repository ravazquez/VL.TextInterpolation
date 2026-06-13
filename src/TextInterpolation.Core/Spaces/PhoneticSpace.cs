using System.Collections.Immutable;
using System.Text.RegularExpressions;
using VL.TextInterpolation.Phonetics;

namespace VL.TextInterpolation;

/// <summary>
/// Interpolates text through phonetically similar words using IPA (International Phonetic Alphabet).
/// Creates transitions that sound smooth when read aloud, passing through words that share phonetic features.
/// 
/// <para>
/// Example: "love" → "lov" → "lav" → "làv" → "làvə" → "amore"
/// The path transitions through words that share phonetic features, creating a
/// sound-based journey between any two words.
/// </para>
/// 
/// <para>
/// Uses a 1.9M word IPA database for pathfinding. Words not in the database
/// are transcribed using rule-based phonetics. Set the data path using
/// <see cref="PhoneticGraphProvider.SetDataPath"/> before first use if needed.
/// </para>
/// </summary>
/// <param name="AllowedLanguages">If specified, only words from these languages are used in paths. Null = all languages.</param>
/// <param name="MaxPathSteps">Maximum number of intermediate words in the phonetic path (default: 12).</param>
/// <param name="FallbackSpace">Space to use when phonetic path cannot be found. Defaults to AlphabeticSpace.</param>
/// <param name="WordByWord">If true, processes multi-word input word by word. If false, treats as single unit.</param>
public sealed record PhoneticSpace(
    IEnumerable<string>? AllowedLanguages = null,
    int MaxPathSteps = 12,
    ITextSpace? FallbackSpace = null,
    bool WordByWord = true
) : TextSpaceBase
{
    private ITextSpace Fallback => FallbackSpace ?? new AlphabeticSpace();
    
    /// <inheritdoc />
    public override string DisplayName => "Phonetic";
    
    /// <inheritdoc />
    public override string Description => 
        "Transitions through phonetically similar words using IPA, creating sound-based morphing.";
    
    /// <inheritdoc />
    public override Granularity Granularity => WordByWord ? Granularity.Word : Granularity.Character;
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "phonetic", "ipa", "sound", "pronunciation", "multilingual", "speech" };
    
    /// <summary>
    /// Creates a PhoneticSpace with default settings.
    /// </summary>
    public static PhoneticSpace Default => new();
    
    /// <summary>
    /// Creates a PhoneticSpace that only uses the specified languages.
    /// </summary>
    /// <param name="languages">ISO language codes (e.g., "es", "en", "fr", "de")</param>
    public static PhoneticSpace WithLanguages(params string[] languages) => 
        new(AllowedLanguages: languages);
    
    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        if (WordByWord && (from.Contains(' ') || to.Contains(' ')))
        {
            return InterpolateWordByWord(from, to, progress);
        }
        
        return InterpolateSingleUnit(from, to, progress);
    }
    
    /// <summary>
    /// Interpolates multi-word text by matching and interpolating words separately.
    /// </summary>
    private InterpolationResult InterpolateWordByWord(string from, string to, float progress)
    {
        var fromWords = TokenizeWords(from);
        var toWords = TokenizeWords(to);
        
        // Simple word pairing by position (can be enhanced with semantic matching later)
        int maxWords = Math.Max(fromWords.Count, toWords.Count);
        var resultWords = new List<string>();
        
        for (int i = 0; i < maxWords; i++)
        {
            string srcWord = i < fromWords.Count ? fromWords[i] : "";
            string tgtWord = i < toWords.Count ? toWords[i] : "";
            
            if (string.IsNullOrEmpty(srcWord))
            {
                // Word appearing - fade in
                float localProgress = Math.Max(0, (progress - 0.5f) * 2);
                int charsToShow = (int)Math.Ceiling(tgtWord.Length * localProgress);
                resultWords.Add(tgtWord.Substring(0, Math.Min(charsToShow, tgtWord.Length)));
            }
            else if (string.IsNullOrEmpty(tgtWord))
            {
                // Word disappearing - fade out
                float localProgress = Math.Min(1, progress * 2);
                int charsToShow = (int)Math.Ceiling(srcWord.Length * (1 - localProgress));
                resultWords.Add(srcWord.Substring(0, Math.Max(0, charsToShow)));
            }
            else
            {
                // Word transitioning
                var wordResult = InterpolateSingleWord(srcWord, tgtWord, progress);
                resultWords.Add(wordResult);
            }
        }
        
        // Remove empty words and join
        string resultText = string.Join(" ", resultWords.Where(w => !string.IsNullOrEmpty(w)));
        
        var characters = resultText
            .Select((c, idx) => new CharacterInfo(c, CharacterState.Transitioning, progress, idx, idx))
            .ToImmutableArray();
        
        return new InterpolationResult(
            resultText,
            progress,
            characters,
            from,
            to,
            DisplayName
        );
    }
    
    /// <summary>
    /// Interpolates a single unit of text (no word tokenization).
    /// </summary>
    private InterpolationResult InterpolateSingleUnit(string from, string to, float progress)
    {
        string result = InterpolateSingleWord(from, to, progress);
        
        var characters = result
            .Select((c, i) => new CharacterInfo(c, CharacterState.Transitioning, progress, i, i))
            .ToImmutableArray();
        
        return new InterpolationResult(
            result,
            progress,
            characters,
            from,
            to,
            DisplayName
        );
    }
    
    /// <summary>
    /// Interpolates a single word through phonetic space.
    /// </summary>
    private string InterpolateSingleWord(string from, string to, float progress)
    {
        // Normalize
        from = from.Trim();
        to = to.Trim();
        
        if (string.IsNullOrEmpty(from) && string.IsNullOrEmpty(to))
            return "";
        
        if (string.IsNullOrEmpty(from))
            return to;
        
        if (string.IsNullOrEmpty(to))
            return from;
        
        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return to;
        
        // Try to find a phonetic path
        List<string>? path = null;
        
        try
        {
            if (PhoneticGraphProvider.IsReady || !PhoneticGraphProvider.IsLoading)
            {
                path = PhoneticGraphProvider.FindPath(from, to, MaxPathSteps);
            }
        }
        catch
        {
            // PhoneticGraph may fail to initialize - fall through to fallback
        }
        
        // Walk the path if we found one
        if (path != null && path.Count >= 2)
        {
            string result = WalkPath(path, progress);
            return PreserveCase(from, to, result, progress);
        }
        
        // Fallback to inner space for unknown words or no path
        var fallbackResult = Fallback.Interpolate(from, to, progress);
        return fallbackResult.Text;
    }
    
    /// <summary>
    /// Walks a phonetic path, returning the word at the given progress.
    /// </summary>
    private static string WalkPath(List<string> path, float progress)
    {
        if (path.Count == 0)
            return "";
        
        if (path.Count == 1)
            return path[0];
        
        // Calculate position in path
        float pathPosition = progress * (path.Count - 1);
        int pathIndex = (int)Math.Round(pathPosition);
        pathIndex = Math.Clamp(pathIndex, 0, path.Count - 1);
        
        return path[pathIndex];
    }
    
    /// <summary>
    /// Preserves capitalization from source/target based on progress.
    /// </summary>
    private static string PreserveCase(string from, string to, string word, float progress)
    {
        string reference = progress < 0.5f ? from : to;
        
        if (string.IsNullOrEmpty(reference) || string.IsNullOrEmpty(word))
            return word;
        
        // Check if reference is all caps
        if (reference.All(c => !char.IsLetter(c) || char.IsUpper(c)))
            return word.ToUpperInvariant();
        
        // Check if reference is title case
        if (char.IsUpper(reference[0]))
        {
            return char.ToUpperInvariant(word[0]) + 
                   (word.Length > 1 ? word.Substring(1).ToLowerInvariant() : "");
        }
        
        return word.ToLowerInvariant();
    }
    
    /// <summary>
    /// Tokenizes text into words.
    /// </summary>
    private static List<string> TokenizeWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new List<string>();
        
        return Regex.Split(text, @"\s+")
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .ToList();
    }
}
