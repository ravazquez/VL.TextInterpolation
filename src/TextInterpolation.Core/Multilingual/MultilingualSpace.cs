using System.Collections.Immutable;
using System.Text.RegularExpressions;
using VL.TextInterpolation.Orthographic;
using VL.TextInterpolation.Phonetics;

namespace VL.TextInterpolation;

/// <summary>
/// Represents a semantic slot: a paired concept that exists in source and/or target.
/// Words are mapped by meaning (via cognate clusters), and their positions interpolate smoothly.
/// </summary>
internal readonly record struct SemanticSlot(
    string SourceWord,
    string TargetWord,
    int SourceStartPos,
    int SourceEndPos,
    int TargetStartPos,
    int TargetEndPos
)
{
    /// <summary>Word only exists in source (will fade out)</summary>
    public bool IsDisappearing => string.IsNullOrEmpty(TargetWord);
    
    /// <summary>Word only exists in target (will fade in)</summary>
    public bool IsAppearing => string.IsNullOrEmpty(SourceWord);
    
    /// <summary>Get interpolated character position</summary>
    public float GetPosition(float progress)
    {
        float srcPos = (SourceStartPos + SourceEndPos) / 2f;
        float tgtPos = (TargetStartPos + TargetEndPos) / 2f;
        
        // For appearing words, start from target position
        if (IsAppearing) return tgtPos;
        // For disappearing words, stay at source position
        if (IsDisappearing) return srcPos;
        
        // Smooth interpolation with ease-in-out
        float t = progress * progress * (3f - 2f * progress);
        return srcPos + (tgtPos - srcPos) * t;
    }
}

/// <summary>
/// Interpolates text through multiple languages, creating transitions that pass through cognates.
/// Like traveling between cities and passing through other countries.
/// 
/// <para>
/// Example: "amor" (ES) → "amore" (IT) → "amour" (FR) → "love" (EN)
/// </para>
/// 
/// <para>
/// The intermediate states surface words from related languages, creating a
/// linguistic journey where spelling evolves smoothly across language boundaries.
/// Uses semantic slots to handle different word orders and counts between languages.
/// </para>
/// </summary>
/// <param name="SimilarityProvider">Provider for computing word similarity. Defaults to Romance languages.</param>
/// <param name="Mode">How to measure word similarity (Orthographic, Phonetic, Semantic).</param>
/// <param name="SourceLanguage">ISO code of source language (e.g., "es"). Null for auto-detect.</param>
/// <param name="TargetLanguage">ISO code of target language (e.g., "en"). Null for auto-detect.</param>
/// <param name="FallbackSpace">Space to use for words not in dictionary. Defaults to AlphabeticSpace.</param>
/// <param name="WordByWord">If true, processes multi-word input word by word. If false, treats as single unit.</param>
/// <param name="AllowedLanguages">If specified, only these languages will be used in morphing paths. Null = all languages.</param>
public sealed record MultilingualSpace(
    IWordSimilarityProvider? SimilarityProvider = null,
    SimilarityMode Mode = SimilarityMode.Orthographic,
    string? SourceLanguage = null,
    string? TargetLanguage = null,
    ITextSpace? FallbackSpace = null,
    bool WordByWord = true,
    IEnumerable<string>? AllowedLanguages = null
) : TextSpaceBase
{
    // Lazy initialization of default provider
    private readonly Lazy<IWordSimilarityProvider> _defaultProvider = 
        new(() => MultilingualDictionaries.Romance);
    
    private IWordSimilarityProvider Provider => SimilarityProvider ?? _defaultProvider.Value;
    private ITextSpace Fallback => FallbackSpace ?? new AlphabeticSpace();
    
    /// <summary>
    /// The set of languages allowed in morphing paths. Null means all languages are allowed.
    /// </summary>
    public IReadOnlySet<string>? LanguageFilter => AllowedLanguages != null 
        ? new HashSet<string>(AllowedLanguages, StringComparer.OrdinalIgnoreCase) 
        : null;
    
    /// <inheritdoc />
    public override string DisplayName => "Multilingual";
    
    /// <inheritdoc />
    public override string Description => 
        "Transitions through cognates across Romance languages, creating a linguistic journey.";
    
    /// <inheritdoc />
    public override Granularity Granularity => WordByWord ? Granularity.Word : Granularity.Character;
    
    /// <inheritdoc />
    public override IEnumerable<string> Tags => 
        new[] { "multilingual", "romance", "cognate", "translation", "language", "spanish", "french", "italian", "portuguese", "german" };
    
    /// <summary>
    /// Creates a MultilingualSpace with the default Romance languages dictionary.
    /// </summary>
    public static MultilingualSpace Romance() => new();
    
    /// <summary>
    /// Creates a MultilingualSpace that only uses the specified languages.
    /// </summary>
    /// <param name="languages">ISO language codes (e.g., "es", "en", "fr", "it", "pt", "de")</param>
    public static MultilingualSpace WithLanguages(params string[] languages) => 
        new(AllowedLanguages: languages);
    
    /// <summary>
    /// Creates a MultilingualSpace with a custom word list.
    /// </summary>
    public static MultilingualSpace WithDictionary(IReadOnlyDictionary<string, IEnumerable<string>> wordsByLanguage) =>
        new(SimilarityProvider: OrthographicSimilarityProvider.FromDictionary(wordsByLanguage));
    
    /// <summary>
    /// Creates a MultilingualSpace for Spanish ↔ English transitions.
    /// </summary>
    public static MultilingualSpace SpanishEnglish() => 
        new(SourceLanguage: "es", TargetLanguage: "en");
    
    /// <inheritdoc />
    protected override InterpolationResult InterpolateCore(string from, string to, float progress)
    {
        if (WordByWord)
        {
            // Check if input contains newlines - use line-by-line interpolation
            if (from.Contains('\n') || to.Contains('\n'))
            {
                return InterpolateLineByLine(from, to, progress);
            }
            return InterpolateWithSemanticSlots(from, to, progress);
        }
        else
        {
            return InterpolateSingleUnit(from, to, progress);
        }
    }
    
    /// <summary>
    /// Interpolates multi-line text by matching and interpolating lines separately.
    /// Preserves line structure and prevents words from jumping between lines.
    /// </summary>
    private InterpolationResult InterpolateLineByLine(string from, string to, float progress)
    {
        var fromLines = from.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var toLines = to.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        
        // Calculate target line count - smooth interpolation
        int fromLineCount = fromLines.Length;
        int toLineCount = toLines.Length;
        int targetLineCount = (int)Math.Round(fromLineCount + (toLineCount - fromLineCount) * progress);
        targetLineCount = Math.Max(1, targetLineCount);
        
        var resultLines = new List<string>();
        
        for (int i = 0; i < targetLineCount; i++)
        {
            // Map this output line to source and target lines
            float fromLineIdx = fromLineCount > 0 ? (float)i / targetLineCount * fromLineCount : 0;
            float toLineIdx = toLineCount > 0 ? (float)i / targetLineCount * toLineCount : 0;
            
            int fromIdx = Math.Min((int)fromLineIdx, fromLineCount - 1);
            int toIdx = Math.Min((int)toLineIdx, toLineCount - 1);
            
            string fromLine = fromIdx >= 0 && fromIdx < fromLineCount ? fromLines[fromIdx] : "";
            string toLine = toIdx >= 0 && toIdx < toLineCount ? toLines[toIdx] : "";
            
            // Calculate target line length
            int targetLineLen = (int)Math.Round(fromLine.Length + (toLine.Length - fromLine.Length) * progress);
            
            // Interpolate content
            string lineContent;
            if (string.IsNullOrEmpty(fromLine) && string.IsNullOrEmpty(toLine))
            {
                lineContent = "";
            }
            else if (string.IsNullOrEmpty(fromLine))
            {
                lineContent = toLine;
            }
            else if (string.IsNullOrEmpty(toLine))
            {
                lineContent = fromLine;
            }
            else
            {
                var lineResult = InterpolateWithSemanticSlots(fromLine, toLine, progress);
                lineContent = lineResult.Text;
            }
            
            resultLines.Add(lineContent);
        }
        
        string resultText = string.Join("\n", resultLines);
        
        var characters = resultText
            .Select((c, idx) => new CharacterInfo(c, CharacterState.Transitioning, progress, idx, idx))
            .ToImmutableArray();
        
        string? srcLang = SourceLanguage ?? DetectLanguage(from);
        string? tgtLang = TargetLanguage ?? DetectLanguage(to);
        
        return new InterpolationResult(
            resultText,
            progress,
            characters,
            from,
            to,
            DisplayName,
            SourceLanguage: srcLang,
            CurrentLanguage: progress < 0.5f ? srcLang : tgtLang,
            TargetLanguage: tgtLang
        );
    }
    
    /// <summary>
    /// Adjusts text to target length by trimming or keeping as-is.
    /// Tries to trim at word boundaries when possible.
    /// </summary>
    private static string AdjustToLength(string text, int targetLength, float progress)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        
        if (text.Length <= targetLength)
            return text; // Don't pad, just keep shorter
        
        // Need to trim - try to trim at word boundary
        if (targetLength <= 0)
            return "";
        
        // Find last space before target length
        int lastSpace = text.LastIndexOf(' ', Math.Min(targetLength, text.Length - 1));
        
        if (lastSpace > targetLength * 0.7) // Only use word boundary if reasonably close
        {
            return text.Substring(0, lastSpace);
        }
        
        // Otherwise just trim
        return text.Substring(0, targetLength);
    }
    
    /// <summary>
    /// Interpolates multi-word text using semantic slots.
    /// Each word pair is matched by meaning (cognate clusters), and positions interpolate smoothly.
    /// Handles different word orders, word counts, and verbosity between languages.
    /// </summary>
    private InterpolationResult InterpolateWithSemanticSlots(string from, string to, float progress)
    {
        // Build semantic slots from source and target
        var slots = BuildSemanticSlots(from, to);
        
        // Interpolate each slot and collect results with positions
        var interpolatedSlots = new List<(float position, string text, string? language, bool isSpace)>();
        
        foreach (var slot in slots)
        {
            // Calculate visibility for appearing/disappearing words
            // Disappearing: visible [0, 0.6], fade out [0.6, 1]
            // Appearing: fade in [0.4, 1], invisible [0, 0.4]
            float visibility = 1f;
            if (slot.IsAppearing)
            {
                visibility = progress < 0.4f ? 0f : (progress - 0.4f) / 0.6f;
            }
            else if (slot.IsDisappearing)
            {
                visibility = progress > 0.6f ? 0f : 1f - (progress / 0.6f);
            }
            
            // Skip if word has faded out completely
            if (visibility <= 0.01f)
                continue;
            
            // Get the interpolated word content
            string srcWord = slot.SourceWord;
            string tgtWord = slot.TargetWord;
            
            // For appearing words, use target word
            if (slot.IsAppearing)
            {
                srcWord = tgtWord;
            }
            // For disappearing words, use source word
            if (slot.IsDisappearing)
            {
                tgtWord = srcWord;
            }
            
            var wordResult = InterpolateSingleWord(srcWord, tgtWord, progress);
            
            // Apply visibility (partial reveal/hide)
            string displayText = wordResult.word;
            if (visibility < 1f && displayText.Length > 0)
            {
                int charsToShow = Math.Max(1, (int)Math.Ceiling(displayText.Length * visibility));
                if (slot.IsAppearing)
                {
                    // Reveal from start
                    displayText = displayText.Substring(0, Math.Min(charsToShow, displayText.Length));
                }
                else if (slot.IsDisappearing)
                {
                    // Hide from end
                    displayText = displayText.Substring(0, Math.Min(charsToShow, displayText.Length));
                }
            }
            
            if (!string.IsNullOrEmpty(displayText))
            {
                float position = slot.GetPosition(progress);
                interpolatedSlots.Add((position, displayText, wordResult.language, false));
            }
        }
        
        // Sort slots by interpolated position
        interpolatedSlots.Sort((a, b) => a.position.CompareTo(b.position));
        
        // Build final string with proper spacing
        var resultBuilder = new System.Text.StringBuilder();
        string? currentLanguage = null;
        
        for (int i = 0; i < interpolatedSlots.Count; i++)
        {
            var slot = interpolatedSlots[i];
            
            if (i > 0 && !slot.isSpace)
            {
                resultBuilder.Append(' '); // Add space between words
            }
            
            resultBuilder.Append(slot.text);
            currentLanguage ??= slot.language;
        }
        
        string resultText = resultBuilder.ToString();
        
        // Build character infos
        var characters = resultText
            .Select((c, i) => new CharacterInfo(c, CharacterState.Transitioning, progress, i, i))
            .ToImmutableArray();
        
        string? srcLang = SourceLanguage ?? DetectLanguage(from);
        string? tgtLang = TargetLanguage ?? DetectLanguage(to);
        
        return new InterpolationResult(
            resultText,
            progress,
            characters,
            from,
            to,
            DisplayName,
            SourceLanguage: srcLang,
            CurrentLanguage: currentLanguage,
            TargetLanguage: tgtLang
        );
    }
    
    /// <summary>
    /// Builds semantic slots by matching words from source to target.
    /// Uses two-layer matching: semantic frames for pairing, cognate clusters for morphing.
    /// Handles unmatched words as appearing or disappearing.
    /// </summary>
    private List<SemanticSlot> BuildSemanticSlots(string from, string to)
    {
        var fromTokens = TokenizeWithPositions(from);
        var toTokens = TokenizeWithPositions(to);
        
        var fromWords = fromTokens.Where(t => t.IsWord).ToList();
        var toWords = toTokens.Where(t => t.IsWord).ToList();
        
        var slots = new List<SemanticSlot>();
        var usedTargetIndices = new HashSet<int>();
        var usedSourceIndices = new HashSet<int>();
        
        // First pass: match words using semantic frames OR cognate clusters
        // This enables "te quiero" ↔ "I love you" matching where "quiero" (want) 
        // can pair with "love" via the AffectionExpression semantic frame
        for (int i = 0; i < fromWords.Count; i++)
        {
            var srcToken = fromWords[i];
            int? bestMatch = null;
            
            // Try to find a match using the two-layer system
            for (int j = 0; j < toWords.Count; j++)
            {
                if (usedTargetIndices.Contains(j))
                    continue;
                
                // CanMatch checks both semantic frames (for pairing) and cognate clusters (for morphing)
                if (MultilingualDictionaries.CanMatch(srcToken.Text, toWords[j].Text))
                {
                    bestMatch = j;
                    break;
                }
            }
            
            if (bestMatch.HasValue)
            {
                var tgtToken = toWords[bestMatch.Value];
                slots.Add(new SemanticSlot(
                    srcToken.Text, tgtToken.Text,
                    srcToken.Start, srcToken.End,
                    tgtToken.Start, tgtToken.End
                ));
                usedTargetIndices.Add(bestMatch.Value);
                usedSourceIndices.Add(i);
            }
        }
        
        // Second pass: match remaining by position (normalized)
        var unmatchedSrc = fromWords.Select((t, i) => (t, i)).Where(x => !usedSourceIndices.Contains(x.i)).ToList();
        var unmatchedTgt = toWords.Select((t, i) => (t, i)).Where(x => !usedTargetIndices.Contains(x.i)).ToList();
        
        int minUnmatched = Math.Min(unmatchedSrc.Count, unmatchedTgt.Count);
        for (int k = 0; k < minUnmatched; k++)
        {
            var srcToken = unmatchedSrc[k].t;
            var tgtToken = unmatchedTgt[k].t;
            slots.Add(new SemanticSlot(
                srcToken.Text, tgtToken.Text,
                srcToken.Start, srcToken.End,
                tgtToken.Start, tgtToken.End
            ));
            usedSourceIndices.Add(unmatchedSrc[k].i);
            usedTargetIndices.Add(unmatchedTgt[k].i);
        }
        
        // Handle leftover source words (will disappear)
        foreach (var (srcToken, i) in fromWords.Select((t, i) => (t, i)))
        {
            if (!usedSourceIndices.Contains(i))
            {
                slots.Add(new SemanticSlot(
                    srcToken.Text, "",
                    srcToken.Start, srcToken.End,
                    from.Length, from.Length // Target position at end
                ));
            }
        }
        
        // Handle leftover target words (will appear)
        foreach (var (tgtToken, i) in toWords.Select((t, i) => (t, i)))
        {
            if (!usedTargetIndices.Contains(i))
            {
                slots.Add(new SemanticSlot(
                    "", tgtToken.Text,
                    to.Length, to.Length, // Source position at end
                    tgtToken.Start, tgtToken.End
                ));
            }
        }
        
        return slots;
    }
    
    /// <summary>
    /// Tokenizes text, recording character positions.
    /// </summary>
    private static List<PositionedToken> TokenizeWithPositions(string text)
    {
        var result = new List<PositionedToken>();
        if (string.IsNullOrEmpty(text))
            return result;
        
        var wordPattern = new Regex(@"(\w+)|(\W+)", RegexOptions.Compiled);
        foreach (Match match in wordPattern.Matches(text))
        {
            bool isWord = match.Groups[1].Success;
            result.Add(new PositionedToken(match.Value, isWord, match.Index, match.Index + match.Length));
        }
        
        return result;
    }
    
    /// <summary>Token with position information</summary>
    private readonly record struct PositionedToken(string Text, bool IsWord, int Start, int End);
    
    /// <summary>
    /// Interpolates text as a single unit (no word tokenization).
    /// </summary>
    private InterpolationResult InterpolateSingleUnit(string from, string to, float progress)
    {
        var result = InterpolateSingleWord(from, to, progress);
        
        var characters = result.word
            .Select((c, i) => new CharacterInfo(c, CharacterState.Transitioning, progress, i, i))
            .ToImmutableArray();
        
        string? srcLang = SourceLanguage ?? DetectLanguage(from);
        string? tgtLang = TargetLanguage ?? DetectLanguage(to);
        
        return new InterpolationResult(
            result.word,
            progress,
            characters,
            from,
            to,
            DisplayName,
            SourceLanguage: srcLang,
            CurrentLanguage: result.language,
            TargetLanguage: tgtLang
        );
    }
    
    /// <summary>
    /// Interpolates a single word through the multilingual space.
    /// </summary>
    private (string word, string? language) InterpolateSingleWord(string from, string to, float progress)
    {
        // Normalize
        from = from.Trim();
        to = to.Trim();
        
        if (string.IsNullOrEmpty(from) && string.IsNullOrEmpty(to))
            return ("", null);
        
        if (string.IsNullOrEmpty(from))
            return (to, TargetLanguage);
        
        if (string.IsNullOrEmpty(to))
            return (from, SourceLanguage);
        
        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return (to, TargetLanguage ?? SourceLanguage);
        
        // Build morphing path based on mode
        string[]? morphingPath = null;
        
        if (Mode == SimilarityMode.Phonetic)
        {
            // Use PhoneticGraph for dynamic any-to-any pathfinding through 1.9M IPA database
            try
            {
                var graphPath = PhoneticGraphProvider.FindPath(from, to, maxSteps: 12);
                if (graphPath != null && graphPath.Count >= 2)
                {
                    morphingPath = graphPath.ToArray();
                }
            }
            catch
            {
                // PhoneticGraph may fail to initialize - fall through to fallback
            }
        }
        else if (Mode == SimilarityMode.Orthographic)
        {
            // Use OrthographicGraph for spelling-based pathfinding through 1.9M word database
            try
            {
                var graphPath = OrthographicGraphProvider.FindPath(from, to, maxSteps: 12);
                if (graphPath != null && graphPath.Count >= 2)
                {
                    morphingPath = graphPath.ToArray();
                }
            }
            catch
            {
                // OrthographicGraph may fail - fall through to cognate clusters
            }
            
            // Fall back to cognate clusters if graph didn't find a path
            if (morphingPath == null)
            {
                var cognatePath = CognateClusters.BuildMorphingPath(from, to);
                if (cognatePath != null && cognatePath.Length >= 2)
                {
                    morphingPath = CognateClusters.FilterPathByLanguages(cognatePath, AllowedLanguages);
                }
            }
        }
        else // Semantic mode
        {
            // Use standard cognate clusters (semantic ordering by language family)
            var cognatePath = CognateClusters.BuildMorphingPath(from, to);
            if (cognatePath != null && cognatePath.Length >= 2)
            {
                // Apply language filter if specified
                morphingPath = CognateClusters.FilterPathByLanguages(cognatePath, AllowedLanguages);
            }
        }
        
        // Walk the morphing path if we found one
        if (morphingPath != null && morphingPath.Length >= 1)
        {
            var (word, lang) = WalkCognatePath(morphingPath, progress);
            // Preserve case from source/target
            return (PreserveCase(from, to, word, progress), lang);
        }
        
        // Try the provider's interpolation (which also uses cognate clusters but with A* fallback)
        var result = Provider.InterpolateWord(from, to, progress);
        
        if (result.Word.Word != null && result.Distance < from.Length)
        {
            // Found a good match in the dictionary
            return (PreserveCase(from, to, result.Word.Word, progress), result.Word.Language);
        }
        
        // Fallback to inner space for unknown words
        var fallbackResult = Fallback.Interpolate(from, to, progress);
        return (fallbackResult.Text, progress < 0.5f ? SourceLanguage : TargetLanguage);
    }
    
    /// <summary>
    /// Walks a pre-defined cognate path, returning the word at the given progress.
    /// </summary>
    private (string word, string? language) WalkCognatePath(string[] path, float progress)
    {
        if (path.Length == 0)
            return ("", null);
        
        if (path.Length == 1)
            return (path[0], CognateClusters.GetLanguage(path[0]));
        
        // Calculate position in path
        float pathPosition = progress * (path.Length - 1);
        int pathIndex = (int)Math.Round(pathPosition);
        pathIndex = Math.Clamp(pathIndex, 0, path.Length - 1);
        
        string word = path[pathIndex];
        return (word, CognateClusters.GetLanguage(word));
    }
    
    /// <summary>
    /// Preserves capitalization from source/target based on progress.
    /// </summary>
    private static string PreserveCase(string from, string to, string word, float progress)
    {
        // Determine reference for case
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
    /// Attempts to detect the language of a word from the dictionary.
    /// </summary>
    private string? DetectLanguage(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        
        // Get first word
        var tokens = TokenizeWithPositions(text);
        var firstWord = tokens.FirstOrDefault(t => t.IsWord).Text?.ToLowerInvariant();
        
        if (string.IsNullOrEmpty(firstWord))
            return null;
        
        // Look up in dictionary
        var match = Provider.AllWords.FirstOrDefault(w => w.Word == firstWord);
        return match.Word != null ? match.Language : null;
    }
}
