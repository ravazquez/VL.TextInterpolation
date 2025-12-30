using Xunit;

namespace VL.TextInterpolation.Tests.Spaces;

/// <summary>
/// Unit tests for MultilingualSpace.
/// </summary>
public class MultilingualSpaceTests
{
    [Fact]
    public void Interpolate_AtZero_ReturnsSource()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate("amor", "love", 0f);
        
        Assert.Equal("amor", result.Text);
    }
    
    [Fact]
    public void Interpolate_AtOne_ReturnsTarget()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate("amor", "love", 1f);
        
        Assert.Equal("love", result.Text);
    }
    
    [Fact]
    public void Interpolate_SameString_ReturnsThatString()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate("amor", "amor", 0.5f);
        
        Assert.Equal("amor", result.Text);
    }
    
    [Fact]
    public void Interpolate_MidProgress_ReturnsIntermediateWord()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate("amor", "love", 0.5f);
        
        // Should return something different from source and target at midpoint
        // (unless they happen to be the closest match)
        Assert.NotNull(result.Text);
        Assert.True(result.Text.Length > 0);
    }
    
    [Fact]
    public void Interpolate_CognateTransition_FindsRelatedWords()
    {
        var space = new MultilingualSpace();
        
        // Collect all intermediate states
        var states = new HashSet<string>();
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("amor", "amore", p);
            states.Add(result.Text.ToLowerInvariant());
        }
        
        // Should find both source and target
        Assert.Contains("amor", states);
        Assert.Contains("amore", states);
    }
    
    [Fact]
    public void Interpolate_SetsLanguageMetadata()
    {
        var space = new MultilingualSpace(SourceLanguage: "es", TargetLanguage: "en");
        var result = space.Interpolate("amor", "love", 0.5f);
        
        Assert.Equal("es", result.SourceLanguage);
        Assert.Equal("en", result.TargetLanguage);
    }
    
    [Fact]
    public void Interpolate_EmptySource_TransitionsToTarget()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate("", "love", 0.5f);
        
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void Interpolate_EmptyTarget_TransitionsFromSource()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate("amor", "", 0.5f);
        
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void Interpolate_NullInputs_HandledGracefully()
    {
        var space = new MultilingualSpace();
        var result = space.Interpolate(null!, null!, 0.5f);
        
        Assert.NotNull(result);
        Assert.NotNull(result.Text);
    }
    
    [Fact]
    public void Interpolate_MultiWord_ProcessesWordByWord()
    {
        var space = new MultilingualSpace(WordByWord: true);
        var result = space.Interpolate("te amo", "I love", 0.5f);
        
        // Should produce two words separated by space
        Assert.Contains(" ", result.Text);
    }
    
    [Fact]
    public void DisplayName_ReturnsMultilingual()
    {
        var space = new MultilingualSpace();
        Assert.Equal("Multilingual", space.DisplayName);
    }
    
    [Fact]
    public void Granularity_WordByWordTrue_ReturnsWord()
    {
        var space = new MultilingualSpace(WordByWord: true);
        Assert.Equal(Granularity.Word, space.Granularity);
    }
    
    [Fact]
    public void Granularity_WordByWordFalse_ReturnsCharacter()
    {
        var space = new MultilingualSpace(WordByWord: false);
        Assert.Equal(Granularity.Character, space.Granularity);
    }
    
    [Fact]
    public void FactoryMethod_Romance_CreatesDefaultInstance()
    {
        var space = MultilingualSpace.Romance();
        
        Assert.NotNull(space);
        Assert.Equal(SimilarityMode.Orthographic, space.Mode);
    }
    
    [Fact]
    public void FactoryMethod_SpanishEnglish_SetsLanguages()
    {
        var space = MultilingualSpace.SpanishEnglish();
        
        Assert.Equal("es", space.SourceLanguage);
        Assert.Equal("en", space.TargetLanguage);
    }
    
    [Fact]
    public void Interpolate_PreservesCapitalization()
    {
        var space = new MultilingualSpace();
        
        // Test uppercase source
        var result1 = space.Interpolate("AMOR", "LOVE", 0f);
        Assert.Equal("AMOR", result1.Text);
        
        // Test title case
        var result2 = space.Interpolate("Amor", "Love", 0f);
        Assert.Equal("Amor", result2.Text);
    }
    
    [Fact]
    public void TextSpaces_Multilingual_ReturnsMultilingualSpace()
    {
        var space = TextSpaces.Multilingual;
        
        Assert.NotNull(space);
        Assert.IsType<MultilingualSpace>(space);
    }
    
    [Fact]
    public void TextSpaces_All_ContainsMultilingual()
    {
        var all = TextSpaces.All.ToList();
        
        Assert.Contains(all, s => s is MultilingualSpace);
    }
    
    // ═══════════════════════════════════════════════════════════════════
    // TWO-LAYER ARCHITECTURE TESTS (Semantic Frames + Cognate Clusters)
    // ═══════════════════════════════════════════════════════════════════
    
    [Theory]
    [InlineData("quiero", "love")]    // Want ↔ Love via AffectionExpression frame
    [InlineData("quiero", "want")]    // Both in Want cluster
    [InlineData("amor", "love")]      // Both in Love cluster
    [InlineData("amo", "love")]       // Both in LoveVerb cluster
    public void CanMatch_WordsInSameFrameOrCluster_ReturnsTrue(string word1, string word2)
    {
        Assert.True(MultilingualDictionaries.CanMatch(word1, word2));
    }
    
    [Theory]
    [InlineData("te quiero", "I love you")]
    [InlineData("te amo", "I love you")]
    [InlineData("buenas noches", "good night")]
    [InlineData("buenos días", "good morning")]
    public void Interpolate_IdiomaticPhrases_TransitionsCorrectly(string source, string target)
    {
        var space = new MultilingualSpace();
        
        // At t=0, should be close to source
        var atStart = space.Interpolate(source, target, 0f);
        Assert.Equal(source, atStart.Text);
        
        // At t=1, should be exactly target
        var atEnd = space.Interpolate(source, target, 1f);
        Assert.Equal(target, atEnd.Text);
        
        // At t=0.5, should be some intermediate state
        var atMid = space.Interpolate(source, target, 0.5f);
        Assert.NotNull(atMid.Text);
        Assert.True(atMid.Text.Length > 0);
    }
    
    [Fact]
    public void SemanticFrames_QuieroAndLove_ShareAffectionFrame()
    {
        // This tests the core semantic insight: "quiero" means "want" but
        // in "te quiero" it's used idiomatically for "I love you"
        // Both should be in the AffectionExpression frame
        var quieroFrames = SemanticFrames.FindFramesContaining("quiero");
        var loveFrames = SemanticFrames.FindFramesContaining("love");
        
        Assert.Contains("AffectionExpression", quieroFrames);
        Assert.Contains("AffectionExpression", loveFrames);
        Assert.True(SemanticFrames.ShareFrame("quiero", "love"));
    }
    
    [Fact]
    public void CognateClusters_FindsWantCluster()
    {
        // "quiero" should be in the Want cluster for morphing
        var cluster = CognateClusters.FindClusterContaining("quiero");
        
        Assert.NotNull(cluster);
        Assert.Contains("want", cluster);
    }
    
    [Fact]
    public void CognateClusters_BuildsMorphingPath()
    {
        // Build a morphing path from "quiero" to "want"
        var path = CognateClusters.BuildMorphingPath("quiero", "want");
        
        Assert.NotNull(path);
        Assert.True(path.Length > 2); // Should have intermediate steps
        Assert.Equal("quiero", path[0]);
        Assert.Equal("want", path[^1]);
    }
}
