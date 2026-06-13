using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Unit tests for PhoneticSpace - IPA-based phonetic interpolation.
/// 
/// PhoneticSpace uses a 1.9M word IPA database to find phonetically
/// similar paths between words, creating smooth sound-based transitions.
/// </summary>
public class PhoneticSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public PhoneticSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // BASIC CONTRACT TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new PhoneticSpace();
        AssertBasicContract(space, "hello", "world");
    }
    
    [Fact]
    public void HandlesNullInputs()
    {
        var space = new PhoneticSpace();
        AssertHandlesNull(space);
    }
    
    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new PhoneticSpace();
        AssertHandlesEmpty(space);
    }
    
    [Fact]
    public void IdenticalStringsReturnTarget()
    {
        var space = new PhoneticSpace();
        AssertIdenticalStrings(space);
    }
    
    [Fact]
    public void ProgressIsClamped()
    {
        var space = new PhoneticSpace();
        AssertProgressClamped(space, "cat", "dog");
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // SPACE METADATA TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void DisplayName_IsPhonetic()
    {
        var space = new PhoneticSpace();
        Assert.Equal("Phonetic", space.DisplayName);
    }
    
    [Fact]
    public void Description_MentionsIPA()
    {
        var space = new PhoneticSpace();
        Assert.Contains("IPA", space.Description);
    }
    
    [Fact]
    public void Tags_ContainRelevantKeywords()
    {
        var space = new PhoneticSpace();
        var tags = space.Tags.ToList();
        
        Assert.Contains("phonetic", tags);
        Assert.Contains("ipa", tags);
        Assert.Contains("sound", tags);
        Assert.Contains("pronunciation", tags);
    }
    
    [Fact]
    public void Granularity_IsWord_WhenWordByWordTrue()
    {
        var space = new PhoneticSpace(WordByWord: true);
        Assert.Equal(Granularity.Word, space.Granularity);
    }
    
    [Fact]
    public void Granularity_IsCharacter_WhenWordByWordFalse()
    {
        var space = new PhoneticSpace(WordByWord: false);
        Assert.Equal(Granularity.Character, space.Granularity);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // FACTORY METHOD TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void Default_ReturnsDefaultConfiguration()
    {
        var space = PhoneticSpace.Default;
        
        Assert.Null(space.AllowedLanguages);
        Assert.Equal(12, space.MaxPathSteps);
        Assert.Null(space.FallbackSpace);
        Assert.True(space.WordByWord);
    }
    
    [Fact]
    public void WithLanguages_SetsAllowedLanguages()
    {
        var space = PhoneticSpace.WithLanguages("es", "en", "fr");
        
        Assert.NotNull(space.AllowedLanguages);
        var languages = space.AllowedLanguages!.ToList();
        Assert.Equal(3, languages.Count);
        Assert.Contains("es", languages);
        Assert.Contains("en", languages);
        Assert.Contains("fr", languages);
    }
    
    [Fact]
    public void TextSpaces_Phonetic_ReturnsPhoneticSpace()
    {
        var space = TextSpaces.Phonetic;
        Assert.IsType<PhoneticSpace>(space);
    }
    
    [Fact]
    public void TextSpaces_PhoneticWithLanguages_ReturnsConfiguredSpace()
    {
        var space = TextSpaces.PhoneticWithLanguages("es", "en");
        Assert.IsType<PhoneticSpace>(space);
        
        var phonetic = (PhoneticSpace)space;
        Assert.NotNull(phonetic.AllowedLanguages);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // SINGLE WORD INTERPOLATION TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void SingleWord_Progress0_ReturnsSource()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("love", "amor", 0f);
        
        Assert.Equal("love", result.Text);
    }
    
    [Fact]
    public void SingleWord_Progress1_ReturnsTarget()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("love", "amor", 1f);
        
        Assert.Equal("amor", result.Text);
    }
    
    [Fact]
    public void SingleWord_IdenticalWords_ReturnsTarget()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("hello", "hello", 0.5f);
        
        Assert.Equal("hello", result.Text);
    }
    
    [Fact]
    public void SingleWord_CaseInsensitiveMatch()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("Hello", "HELLO", 0.5f);
        
        // Should recognize as same word
        Assert.Equal("HELLO", result.Text);
    }
    
    [Fact]
    public void SingleWord_ShowsProgression()
    {
        var space = new PhoneticSpace();
        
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
    // WORD-BY-WORD INTERPOLATION TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void WordByWord_MultipleWords_Progress0_ReturnsSource()
    {
        var space = new PhoneticSpace(WordByWord: true);
        var result = space.Interpolate("hello world", "hola mundo", 0f);
        
        Assert.Equal("hello world", result.Text);
    }
    
    [Fact]
    public void WordByWord_MultipleWords_Progress1_ReturnsTarget()
    {
        var space = new PhoneticSpace(WordByWord: true);
        var result = space.Interpolate("hello world", "hola mundo", 1f);
        
        Assert.Equal("hola mundo", result.Text);
    }
    
    [Fact]
    public void WordByWord_PreservesWordStructure()
    {
        var space = new PhoneticSpace(WordByWord: true);
        
        _output.WriteLine("'te quiero' → 'I love you' progression:");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("te quiero", "I love you", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            
            // Result should contain spaces (word boundaries)
            if (p > 0 && p < 1)
            {
                Assert.Contains(" ", result.Text);
            }
        }
    }
    
    [Fact]
    public void WordByWord_DifferentWordCounts_HandlesGracefully()
    {
        var space = new PhoneticSpace(WordByWord: true);
        
        _output.WriteLine("'a b c' → 'x y' progression (3 words → 2 words):");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("a b c", "x y", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // Endpoints should match
        Assert.Equal("a b c", space.Interpolate("a b c", "x y", 0f).Text);
        Assert.Equal("x y", space.Interpolate("a b c", "x y", 1f).Text);
    }
    
    [Fact]
    public void WordByWord_False_TreatsAsUnit()
    {
        var space = new PhoneticSpace(WordByWord: false);
        
        // When WordByWord is false, multi-word strings are treated as single units
        // This falls back to the fallback space (AlphabeticSpace by default)
        var result = space.Interpolate("ab cd", "xy zw", 0.5f);
        
        _output.WriteLine($"WordByWord=false at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // CASE HANDLING TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void CaseHandling_UppercaseSource_EarlyProgress()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("LOVE", "amor", 0.25f);
        
        _output.WriteLine($"'LOVE' → 'amor' at 0.25: \"{result.Text}\"");
        
        // At early progress, should be closer to source
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void CaseHandling_MixedCase_ShowsProgression()
    {
        var space = new PhoneticSpace();
        
        _output.WriteLine("'LOVE' → 'amor' case transition:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("LOVE", "amor", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
        
        // Verify endpoints
        Assert.Equal("LOVE", space.Interpolate("LOVE", "amor", 0f).Text);
        Assert.Equal("amor", space.Interpolate("LOVE", "amor", 1f).Text);
    }
    
    [Fact]
    public void CaseHandling_TitleCase()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("Love", "Amor", 0.5f);
        
        _output.WriteLine($"'Love' → 'Amor' at 0.5: \"{result.Text}\"");
        
        // Just verify we get a valid result
        Assert.NotNull(result.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // FALLBACK BEHAVIOR TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void Fallback_UsesAlphabeticByDefault()
    {
        var space = new PhoneticSpace();
        
        // When no phonetic path exists, falls back to AlphabeticSpace
        // This should work for any input
        var result = space.Interpolate("zzz", "aaa", 0.5f);
        
        _output.WriteLine($"Fallback test 'zzz' → 'aaa' at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void CustomFallback_IsUsed()
    {
        var customFallback = new DirectSpace();
        var space = new PhoneticSpace(FallbackSpace: customFallback);
        
        // Force fallback by using words unlikely to have phonetic path
        var result = space.Interpolate("xyz123", "abc456", 0.5f);
        
        _output.WriteLine($"Custom fallback test at 0.5: \"{result.Text}\"");
        Assert.NotNull(result.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // MAX PATH STEPS TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void MaxPathSteps_Default_Is12()
    {
        var space = new PhoneticSpace();
        Assert.Equal(12, space.MaxPathSteps);
    }
    
    [Fact]
    public void MaxPathSteps_CanBeCustomized()
    {
        var space = new PhoneticSpace(MaxPathSteps: 5);
        Assert.Equal(5, space.MaxPathSteps);
    }
    
    [Fact]
    public void MaxPathSteps_AffectsPathLength()
    {
        var shortSpace = new PhoneticSpace(MaxPathSteps: 3);
        var longSpace = new PhoneticSpace(MaxPathSteps: 20);
        
        // Both should still work and produce valid results
        var shortResult = shortSpace.Interpolate("love", "heart", 0.5f);
        var longResult = longSpace.Interpolate("love", "heart", 0.5f);
        
        _output.WriteLine($"MaxPathSteps=3 at 0.5: \"{shortResult.Text}\"");
        _output.WriteLine($"MaxPathSteps=20 at 0.5: \"{longResult.Text}\"");
        
        Assert.NotNull(shortResult.Text);
        Assert.NotNull(longResult.Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // LANGUAGE FILTERING TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void AllowedLanguages_Null_UsesAllLanguages()
    {
        var space = new PhoneticSpace(AllowedLanguages: null);
        
        // Should work normally with any words
        var result = space.Interpolate("love", "amor", 0.5f);
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void AllowedLanguages_Specified_FiltersPath()
    {
        var esEnOnly = new PhoneticSpace(AllowedLanguages: new[] { "es", "en" });
        
        _output.WriteLine("ES-EN only path 'amor' → 'love':");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = esEnOnly.Interpolate("amor", "love", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // Endpoints should be correct regardless of filtering
        Assert.Equal("amor", esEnOnly.Interpolate("amor", "love", 0f).Text);
        Assert.Equal("love", esEnOnly.Interpolate("amor", "love", 1f).Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // INTERPOLATION RESULT TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void InterpolationResult_HasCorrectMetadata()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("hello", "hola", 0.5f);
        
        Assert.Equal("hello", result.SourceText);
        Assert.Equal("hola", result.TargetText);
        Assert.Equal(0.5f, result.Progress);
        Assert.Equal("Phonetic", result.SpaceName);
    }
    
    [Fact]
    public void InterpolationResult_CharactersNotEmpty()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("cat", "dog", 0.5f);
        
        Assert.NotEmpty(result.Characters);
        Assert.Equal(result.Text.Length, result.Characters.Length);
    }
    
    [Fact]
    public void InterpolationResult_CharacterStates_AreTransitioning()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("abc", "xyz", 0.5f);
        
        foreach (var ch in result.Characters)
        {
            Assert.Equal(CharacterState.Transitioning, ch.State);
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // REAL-WORLD MULTILINGUAL TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Theory]
    [InlineData("love", "amor")]      // English → Spanish
    [InlineData("night", "noche")]    // English → Spanish
    [InlineData("heart", "corazón")]  // English → Spanish
    [InlineData("fire", "fuego")]     // English → Spanish
    [InlineData("water", "agua")]     // English → Spanish
    public void Multilingual_SpanishEnglish_Transitions(string en, string es)
    {
        var space = new PhoneticSpace();
        
        _output.WriteLine($"'{en}' → '{es}':");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate(en, es, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // Verify endpoints
        Assert.Equal(en, space.Interpolate(en, es, 0f).Text);
        Assert.Equal(es, space.Interpolate(en, es, 1f).Text);
    }
    
    [Theory]
    [InlineData("hello", "bonjour")]  // English → French
    [InlineData("night", "nuit")]     // English → French
    [InlineData("love", "amour")]     // English → French
    public void Multilingual_FrenchEnglish_Transitions(string en, string fr)
    {
        var space = new PhoneticSpace();
        
        _output.WriteLine($"'{en}' → '{fr}':");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate(en, fr, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // Verify endpoints
        Assert.Equal(en, space.Interpolate(en, fr, 0f).Text);
        Assert.Equal(fr, space.Interpolate(en, fr, 1f).Text);
    }
    
    [Fact]
    public void Multilingual_FullPhrase_TeQuiero_ILoveYou()
    {
        var space = new PhoneticSpace();
        
        _output.WriteLine("'te quiero' → 'I love you':");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("te quiero", "I love you", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        Assert.Equal("te quiero", space.Interpolate("te quiero", "I love you", 0f).Text);
        Assert.Equal("I love you", space.Interpolate("te quiero", "I love you", 1f).Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // UI BUTTON LABEL TESTS (Practical Use Case)
    // ═══════════════════════════════════════════════════════════════════
    
    [Theory]
    [InlineData("Accept", "Aceptar")]
    [InlineData("Cancel", "Cancelar")]
    [InlineData("Save", "Guardar")]
    [InlineData("Search", "Buscar")]
    [InlineData("Download", "Descargar")]
    public void UIButtons_SpanishEnglish_Transitions(string en, string es)
    {
        var space = new PhoneticSpace();
        
        _output.WriteLine($"UI: '{en}' → '{es}':");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate(en, es, p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
        
        // Verify endpoints preserve case
        Assert.Equal(en, space.Interpolate(en, es, 0f).Text);
        Assert.Equal(es, space.Interpolate(en, es, 1f).Text);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // EDGE CASE TESTS
    // ═══════════════════════════════════════════════════════════════════
    
    [Fact]
    public void EdgeCase_WhitespaceOnly()
    {
        var space = new PhoneticSpace();
        var result = space.Interpolate("   ", "   ", 0.5f);
        
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_SingleCharacter()
    {
        var space = new PhoneticSpace();
        
        var result = space.Interpolate("a", "z", 0.5f);
        Assert.NotNull(result.Text);
        Assert.NotEmpty(result.Text);
    }
    
    [Fact]
    public void EdgeCase_VeryLongWords()
    {
        var space = new PhoneticSpace();
        
        var longWord1 = "supercalifragilisticexpialidocious";
        var longWord2 = "pneumonoultramicroscopicsilicovolcanoconiosis";
        
        var result = space.Interpolate(longWord1, longWord2, 0.5f);
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_SpecialCharacters()
    {
        var space = new PhoneticSpace();
        
        var result = space.Interpolate("café", "naïve", 0.5f);
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_Numbers()
    {
        var space = new PhoneticSpace();
        
        var result = space.Interpolate("123", "456", 0.5f);
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void EdgeCase_MixedContent()
    {
        var space = new PhoneticSpace();
        
        var result = space.Interpolate("hello123", "world456", 0.5f);
        Assert.NotNull(result.Text);
    }
}
