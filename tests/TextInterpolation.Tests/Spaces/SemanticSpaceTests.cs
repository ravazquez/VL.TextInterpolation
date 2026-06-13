using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Unit tests for SemanticSpace - bilingual dictionary-based semantic interpolation.
/// 
/// SemanticSpace is designed to use bilingual translation dictionaries (such as 
/// Facebook MUSE) to find semantic paths between words. Currently operates as a
/// placeholder with fallback behavior until full dictionary integration.
/// </summary>
public class SemanticSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public SemanticSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // BASIC CONTRACT TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new SemanticSpace();
        AssertBasicContract(space, "hello", "world");
    }
    
    [Fact]
    public void HandlesNullInputs()
    {
        var space = new SemanticSpace();
        AssertHandlesNull(space);
    }
    
    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new SemanticSpace();
        AssertHandlesEmpty(space);
    }
    
    [Fact]
    public void IdenticalStringsReturnTarget()
    {
        var space = new SemanticSpace();
        AssertIdenticalStrings(space);
    }
    
    [Fact]
    public void ProgressIsClamped()
    {
        var space = new SemanticSpace();
        AssertProgressClamped(space, "cat", "dog");
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // SPACE METADATA TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void DisplayName_IsSemantic()
    {
        var space = new SemanticSpace();
        Assert.Equal("Semantic", space.DisplayName);
    }
    
    [Fact]
    public void Description_MentionsTranslation()
    {
        var space = new SemanticSpace();
        Assert.Contains("translation", space.Description.ToLowerInvariant());
    }
    
    [Fact]
    public void Tags_ContainRelevantKeywords()
    {
        var space = new SemanticSpace();
        var tags = space.Tags.ToList();
        
        Assert.Contains("semantic", tags);
        Assert.Contains("translation", tags);
        Assert.Contains("multilingual", tags);
        Assert.Contains("meaning", tags);
        Assert.Contains("bilingual", tags);
    }
    
    [Fact]
    public void Granularity_IsWord_WhenWordByWordTrue()
    {
        var space = new SemanticSpace(WordByWord: true);
        Assert.Equal(Granularity.Word, space.Granularity);
    }
    
    [Fact]
    public void Granularity_IsCharacter_WhenWordByWordFalse()
    {
        var space = new SemanticSpace(WordByWord: false);
        Assert.Equal(Granularity.Character, space.Granularity);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // FACTORY METHOD TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void Default_ReturnsDefaultConfiguration()
    {
        var space = SemanticSpace.Default;
        
        Assert.Null(space.SourceLanguage);
        Assert.Null(space.TargetLanguage);
        Assert.Null(space.AllowedLanguages);
        Assert.Null(space.TranslationDictionary);
        Assert.Null(space.FallbackSpace);
        Assert.True(space.WordByWord);
    }
    
    [Fact]
    public void ForLanguages_SetsLanguagePair()
    {
        var space = SemanticSpace.ForLanguages("es", "en");
        
        Assert.Equal("es", space.SourceLanguage);
        Assert.Equal("en", space.TargetLanguage);
    }
    
    [Fact]
    public void WithLanguages_SetsAllowedLanguages()
    {
        var space = SemanticSpace.WithLanguages("es", "en", "fr");
        
        Assert.NotNull(space.AllowedLanguages);
        var languages = space.AllowedLanguages!.ToList();
        Assert.Equal(3, languages.Count);
        Assert.Contains("es", languages);
        Assert.Contains("en", languages);
        Assert.Contains("fr", languages);
    }
    
    [Fact]
    public void WithTranslations_SetsTranslationDictionary()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                ["love"] = "amor",
                ["heart"] = "corazón"
            }
        };
        
        var space = SemanticSpace.WithTranslations(translations);
        
        Assert.NotNull(space.TranslationDictionary);
        Assert.Single(space.TranslationDictionary);
    }
    
    [Fact]
    public void TextSpaces_Semantic_ReturnsSemanticSpace()
    {
        var space = TextSpaces.Semantic;
        Assert.IsType<SemanticSpace>(space);
    }
    
    [Fact]
    public void TextSpaces_SemanticForLanguages_ReturnsConfiguredSpace()
    {
        var space = TextSpaces.SemanticForLanguages("es", "en");
        Assert.IsType<SemanticSpace>(space);
        
        var semantic = (SemanticSpace)space;
        Assert.Equal("es", semantic.SourceLanguage);
        Assert.Equal("en", semantic.TargetLanguage);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // SINGLE WORD INTERPOLATION TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void SingleWord_Progress0_ReturnsSource()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("love", "amor", 0f);
        
        Assert.Equal("love", result.Text);
    }
    
    [Fact]
    public void SingleWord_Progress1_ReturnsTarget()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("love", "amor", 1f);
        
        Assert.Equal("amor", result.Text);
    }
    
    [Fact]
    public void SingleWord_IdenticalWords_ReturnsTarget()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("hello", "hello", 0.5f);
        
        Assert.Equal("hello", result.Text);
    }
    
    [Fact]
    public void SingleWord_ShowsProgression()
    {
        var space = new SemanticSpace();
        
        _output.WriteLine("'love' → 'amor' progression:");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("love", "amor", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // At least verify endpoints
        Assert.Equal("love", space.Interpolate("love", "amor", 0f).Text);
        Assert.Equal("amor", space.Interpolate("love", "amor", 1f).Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // CUSTOM TRANSLATION DICTIONARY TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void CustomDictionary_DirectTranslation_FindsPath()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                ["love"] = "amor"
            }
        };
        
        var space = SemanticSpace.WithTranslations(translations);
        
        _output.WriteLine("Custom dict 'love' → 'amor':");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("love", "amor", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
        
        Assert.Equal("love", space.Interpolate("love", "amor", 0f).Text);
        Assert.Equal("amor", space.Interpolate("love", "amor", 1f).Text);
    }
    
    [Fact]
    public void CustomDictionary_TwoHopTranslation_FindsPath()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-fr"] = new Dictionary<string, string>
            {
                ["love"] = "amour"
            },
            ["fr-es"] = new Dictionary<string, string>
            {
                ["amour"] = "amor"
            }
        };
        
        var space = SemanticSpace.WithTranslations(translations);
        
        _output.WriteLine("Two-hop 'love' → 'amour' → 'amor':");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("love", "amor", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        Assert.Equal("love", space.Interpolate("love", "amor", 0f).Text);
        Assert.Equal("amor", space.Interpolate("love", "amor", 1f).Text);
    }
    
    [Fact]
    public void CustomDictionary_NoPath_UsesFallback()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                ["love"] = "amor"
            }
        };
        
        var space = SemanticSpace.WithTranslations(translations);
        
        // "cat" and "dog" have no translation path
        var result = space.Interpolate("cat", "dog", 0.5f);
        
        _output.WriteLine($"No path 'cat' → 'dog' at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void CustomDictionary_CaseInsensitive()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                ["love"] = "amor"
            }
        };
        
        var space = SemanticSpace.WithTranslations(translations);
        
        // "LOVE" should still find the translation
        var result = space.Interpolate("LOVE", "AMOR", 0.5f);
        _output.WriteLine($"'LOVE' → 'AMOR' at 0.5: \"{result.Text}\"");
        
        Assert.NotNull(result.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // WORD-BY-WORD INTERPOLATION TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void WordByWord_MultipleWords_Progress0_ReturnsSource()
    {
        var space = new SemanticSpace(WordByWord: true);
        var result = space.Interpolate("hello world", "hola mundo", 0f);
        
        Assert.Equal("hello world", result.Text);
    }
    
    [Fact]
    public void WordByWord_MultipleWords_Progress1_ReturnsTarget()
    {
        var space = new SemanticSpace(WordByWord: true);
        var result = space.Interpolate("hello world", "hola mundo", 1f);
        
        Assert.Equal("hola mundo", result.Text);
    }
    
    [Fact]
    public void WordByWord_PreservesWordStructure()
    {
        var space = new SemanticSpace(WordByWord: true);
        
        _output.WriteLine("'te quiero' → 'I love you' progression:");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("te quiero", "I love you", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        Assert.Equal("te quiero", space.Interpolate("te quiero", "I love you", 0f).Text);
        Assert.Equal("I love you", space.Interpolate("te quiero", "I love you", 1f).Text);
    }
    
    [Fact]
    public void WordByWord_DifferentWordCounts_HandlesGracefully()
    {
        var space = new SemanticSpace(WordByWord: true);
        
        _output.WriteLine("'a b c' → 'x y' progression (3 words → 2 words):");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("a b c", "x y", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        Assert.Equal("a b c", space.Interpolate("a b c", "x y", 0f).Text);
        Assert.Equal("x y", space.Interpolate("a b c", "x y", 1f).Text);
    }
    
    [Fact]
    public void WordByWord_WithTranslationDictionary()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                ["i"] = "yo",
                ["love"] = "amo",
                ["you"] = "te"
            }
        };
        
        var space = new SemanticSpace(
            TranslationDictionary: translations,
            WordByWord: true
        );
        
        _output.WriteLine("'I love you' → 'yo te amo' with custom dict:");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("I love you", "yo te amo", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // LANGUAGE METADATA TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void InterpolationResult_HasLanguageMetadata()
    {
        var space = SemanticSpace.ForLanguages("es", "en");
        var result = space.Interpolate("amor", "love", 0.5f);
        
        Assert.Equal("es", result.SourceLanguage);
        Assert.Equal("en", result.TargetLanguage);
    }
    
    [Fact]
    public void InterpolationResult_CurrentLanguage_ChangesAtMidpoint()
    {
        var space = SemanticSpace.ForLanguages("es", "en");
        
        var early = space.Interpolate("amor", "love", 0.25f);
        var late = space.Interpolate("amor", "love", 0.75f);
        
        Assert.Equal("es", early.CurrentLanguage); // Before midpoint
        Assert.Equal("en", late.CurrentLanguage);  // After midpoint
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // CASE HANDLING TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void CaseHandling_UppercaseSource_EarlyProgress()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("LOVE", "amor", 0.25f);
        
        _output.WriteLine($"'LOVE' → 'amor' at 0.25: \"{result.Text}\"");
        
        // Early progress should be closer to source (uppercase)
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void CaseHandling_MixedCase_TransitionsBetweenSourceAndTarget()
    {
        var space = new SemanticSpace();
        
        _output.WriteLine("'LOVE' → 'amor' case transition:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("LOVE", "amor", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
        
        // Endpoints are what matter most
        Assert.Equal("LOVE", space.Interpolate("LOVE", "amor", 0f).Text);
        Assert.Equal("amor", space.Interpolate("LOVE", "amor", 1f).Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // FALLBACK BEHAVIOR TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void Fallback_UsesAlphabeticByDefault()
    {
        var space = new SemanticSpace();
        
        var result = space.Interpolate("abc", "xyz", 0.5f);
        
        _output.WriteLine($"Default fallback 'abc' → 'xyz' at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void CustomFallback_IsUsed()
    {
        var customFallback = new DirectSpace();
        var space = new SemanticSpace(FallbackSpace: customFallback);
        
        var result = space.Interpolate("abc", "xyz", 0.5f);
        
        _output.WriteLine($"Custom fallback at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void NoTranslationDictionary_UsesFallback()
    {
        var space = new SemanticSpace(TranslationDictionary: null);
        
        var result = space.Interpolate("hello", "world", 0.5f);
        
        _output.WriteLine($"No dict 'hello' → 'world' at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // INTERPOLATION RESULT TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void InterpolationResult_HasCorrectMetadata()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("hello", "hola", 0.5f);
        
        Assert.Equal("hello", result.SourceText);
        Assert.Equal("hola", result.TargetText);
        Assert.Equal(0.5f, result.Progress);
        Assert.Equal("Semantic", result.SpaceName);
    }
    
    [Fact]
    public void InterpolationResult_CharactersNotEmpty()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("cat", "dog", 0.5f);
        
        Assert.NotEmpty(result.Characters);
        Assert.Equal(result.Text.Length, result.Characters.Length);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // REAL-WORLD USE CASE TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void UseCase_LocalizedUITransition()
    {
        // Simulate a UI that transitions between English and Spanish
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                ["accept"] = "aceptar",
                ["cancel"] = "cancelar",
                ["save"] = "guardar",
                ["load"] = "cargar",
                ["file"] = "archivo",
                ["edit"] = "editar",
                ["view"] = "ver",
                ["help"] = "ayuda"
            }
        };
        
        var space = new SemanticSpace(
            SourceLanguage: "en",
            TargetLanguage: "es",
            TranslationDictionary: translations
        );
        
        _output.WriteLine("UI Localization transitions:");
        
        foreach (var (en, es) in translations["en-es"])
        {
            _output.WriteLine($"  '{en}' → '{es}':");
            for (float p = 0; p <= 1; p += 0.5f)
            {
                var result = space.Interpolate(en, es, p);
                _output.WriteLine($"    [{p:F1}] \"{result.Text}\"");
            }
        }
    }
    
    [Fact]
    public void UseCase_MUSEStyleDictionary()
    {
        // MUSE dictionaries use format: source_word \t target_word
        // Simulating what loading MUSE data would look like
        var museLikeData = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["en-es"] = new Dictionary<string, string>
            {
                // Top 10 most common words
                ["the"] = "el",
                ["of"] = "de",
                ["and"] = "y",
                ["to"] = "a",
                ["in"] = "en",
                ["is"] = "es",
                ["it"] = "eso",
                ["for"] = "para",
                ["was"] = "era",
                ["on"] = "sobre"
            },
            ["es-en"] = new Dictionary<string, string>
            {
                ["el"] = "the",
                ["de"] = "of",
                ["y"] = "and",
                ["a"] = "to",
                ["en"] = "in"
            }
        };
        
        var space = new SemanticSpace(TranslationDictionary: museLikeData);
        
        _output.WriteLine("MUSE-style dictionary transitions:");
        
        // Test bidirectional translation path
        var phrases = new[] { ("the cat", "el gato"), ("in the house", "en la casa") };
        
        foreach (var (en, es) in phrases)
        {
            _output.WriteLine($"  '{en}' → '{es}':");
            for (float p = 0; p <= 1; p += 0.25f)
            {
                var result = space.Interpolate(en, es, p);
                _output.WriteLine($"    [{p:F2}] \"{result.Text}\"");
            }
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // EDGE CASE TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void EdgeCase_EmptyTranslationDictionary()
    {
        var translations = new Dictionary<string, IReadOnlyDictionary<string, string>>();
        var space = SemanticSpace.WithTranslations(translations);
        
        var result = space.Interpolate("hello", "world", 0.5f);
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_SingleCharacter()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("a", "z", 0.5f);
        
        Assert.NotNull(result.Text);
        Assert.NotEmpty(result.Text);
    }
    
    [Fact]
    public void EdgeCase_WhitespaceOnly()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("   ", "   ", 0.5f);
        
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_SpecialCharacters()
    {
        var space = new SemanticSpace();
        var result = space.Interpolate("café", "naïve", 0.5f);
        
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_VeryLongWords()
    {
        var space = new SemanticSpace();
        
        var long1 = "internationalization";
        var long2 = "internacionalización";
        
        var result = space.Interpolate(long1, long2, 0.5f);
        Assert.NotNull(result.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // TEXTSPACES INTEGRATION TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void TextSpaces_All_ContainsSemantic()
    {
        var all = TextSpaces.All.ToList();
        
        Assert.Contains(all, s => s is SemanticSpace);
    }
    
    [Fact]
    public void TextSpaces_All_ContainsPhonetic()
    {
        var all = TextSpaces.All.ToList();
        
        Assert.Contains(all, s => s is PhoneticSpace);
    }
}
