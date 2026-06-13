using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace VL.TextInterpolation;

/// <summary>
/// Interpolates text through semantically related words using bilingual dictionaries.
/// Creates transitions that preserve meaning while smoothly morphing through translations.
/// 
/// <para>
/// Example: "love" → "amor" transitions through: love → amour → amore → amor
/// The path passes through translations that bridge the semantic meaning across languages.
/// </para>
/// 
/// <para>
/// <b>Current Status:</b> This space is designed to use bilingual translation dictionaries
/// (such as Facebook MUSE dictionaries) to find semantic paths between words. 
/// Full dictionary support is planned for future versions.
/// </para>
/// 
/// <para>
/// <b>Data Sources:</b> For production use, consider the MUSE bilingual dictionaries
/// which provide 110 language pairs with up to 100k word translations each.
/// See: https://github.com/facebookresearch/MUSE
/// </para>
/// </summary>
/// <param name="SourceLanguage">ISO code of source language (e.g., "es"). Null for auto-detect.</param>
/// <param name="TargetLanguage">ISO code of target language (e.g., "en"). Null for auto-detect.</param>
/// <param name="AllowedLanguages">If specified, only these languages are used in translation paths. Null = all languages.</param>
/// <param name="TranslationDictionary">Optional custom translation dictionary (word pairs by language).</param>
/// <param name="FallbackSpace">Space to use when no semantic path exists. Defaults to AlphabeticSpace.</param>
/// <param name="WordByWord">If true, processes multi-word input word by word. If false, treats as single unit.</param>
public sealed record SemanticSpace(
    string? SourceLanguage = null,
    string? TargetLanguage = null,
    IEnumerable<string>? AllowedLanguages = null,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? TranslationDictionary = null,
    ITextSpace? FallbackSpace = null,
    bool WordByWord = true
) : TextSpaceBase
{
    private ITextSpace Fallback => FallbackSpace ?? new AlphabeticSpace();
    
    /// <inheritdoc />
    public override string DisplayName => "Semantic";
    
    /// <inheritdoc />
    public override string Description => 
        "Transitions through semantically related words across languages using translation dictionaries.";
    
    /// <inheritdoc />
    public override Granularity Granularity => WordByWord ? Granularity.Word : Granularity.Character;
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "semantic", "translation", "multilingual", "meaning", "bilingual", "dictionary" };
    
    /// <summary>
    /// Creates a SemanticSpace with default settings.
    /// </summary>
    public static SemanticSpace Default => new();
    
    /// <summary>
    /// Creates a SemanticSpace for specific language pair transition.
    /// </summary>
    /// <param name="sourceLanguage">ISO code (e.g., "es" for Spanish)</param>
    /// <param name="targetLanguage">ISO code (e.g., "en" for English)</param>
    public static SemanticSpace ForLanguages(string sourceLanguage, string targetLanguage) =>
        new(SourceLanguage: sourceLanguage, TargetLanguage: targetLanguage);
    
    /// <summary>
    /// Creates a SemanticSpace that only uses the specified languages.
    /// </summary>
    /// <param name="languages">ISO language codes (e.g., "es", "en", "fr")</param>
    public static SemanticSpace WithLanguages(params string[] languages) =>
        new(AllowedLanguages: languages);
    
    /// <summary>
    /// Creates a SemanticSpace with a custom translation dictionary.
    /// </summary>
    /// <param name="translations">Dictionary mapping source words to target translations by language pair (e.g., "en-es" → { "love" → "amor" })</param>
    public static SemanticSpace WithTranslations(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> translations) =>
        new(TranslationDictionary: translations);
    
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
            DisplayName,
            SourceLanguage: SourceLanguage,
            CurrentLanguage: progress < 0.5f ? SourceLanguage : TargetLanguage,
            TargetLanguage: TargetLanguage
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
            DisplayName,
            SourceLanguage: SourceLanguage,
            CurrentLanguage: progress < 0.5f ? SourceLanguage : TargetLanguage,
            TargetLanguage: TargetLanguage
        );
    }
    
    /// <summary>
    /// Interpolates a single word through semantic space.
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
        
        // Try to find a semantic path using the translation dictionary
        List<string>? path = null;
        
        if (TranslationDictionary != null)
        {
            path = FindTranslationPath(from, to);
        }
        
        // Walk the path if we found one
        if (path != null && path.Count >= 2)
        {
            string result = WalkPath(path, progress);
            return PreserveCase(from, to, result, progress);
        }
        
        // Fallback: direct transition using inner space
        var fallbackResult = Fallback.Interpolate(from, to, progress);
        return fallbackResult.Text;
    }
    
    /// <summary>
    /// Finds a translation path between two words using the dictionary.
    /// This is a simplified implementation - a full version would use graph search.
    /// </summary>
    private List<string>? FindTranslationPath(string from, string to)
    {
        if (TranslationDictionary == null)
            return null;
        
        // Simple two-hop search: from → intermediate → to
        var path = new List<string> { from };
        
        // Try to find direct or two-hop translation
        foreach (var (langPair, translations) in TranslationDictionary)
        {
            // Check if we can translate from source
            if (translations.TryGetValue(from.ToLowerInvariant(), out var intermediate))
            {
                // Check if intermediate leads to target
                if (intermediate.Equals(to, StringComparison.OrdinalIgnoreCase))
                {
                    path.Add(to);
                    return path;
                }
                
                // Try to find next hop
                foreach (var (nextPair, nextTranslations) in TranslationDictionary)
                {
                    if (nextTranslations.TryGetValue(intermediate.ToLowerInvariant(), out var final) &&
                        final.Equals(to, StringComparison.OrdinalIgnoreCase))
                    {
                        path.Add(intermediate);
                        path.Add(to);
                        return path;
                    }
                }
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// Walks a semantic path, returning the word at the given progress.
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
