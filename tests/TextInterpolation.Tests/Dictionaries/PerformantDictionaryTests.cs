using VL.TextInterpolation.Dictionaries;
using Xunit;

namespace TextInterpolation.Tests.Dictionaries;

/// <summary>
/// Tests for PerformantDictionary - indexing and caching.
/// </summary>
public class PerformantDictionaryTests
{
    // Common word ladder words for testing
    private static readonly string[] WordLadderWords = new[]
    {
        // 3-letter with complete connectivity paths
        // cat → cot → cog → dog (classic word ladder)
        "cat", "bat", "hat", "rat", "mat", "sat", "pat",
        "car", "bar", "tar", "jar", "war", "far",
        "can", "ban", "man", "pan", "ran", "tan", "van",
        "cap", "gap", "lap", "map", "nap", "tap", "zap",
        "cot", "dot", "got", "hot", "lot", "not", "pot", "cog", // cog bridges cot→dog
        "cut", "but", "gut", "hut", "jut", "nut", "put", "rut",
        "dog", "bog", "cog", "fog", "hog", "jog", "log", "dag", "dug", "dig", "dot", // more connectivity
        "dig", "big", "fig", "gig", "pig", "rig", "wig",
        "dug", "bug", "hug", "jug", "mug", "pug", "rug", "tug", // Added for connectivity
        // 4-letter
        "cold", "bold", "fold", "gold", "hold", "mold", "sold", "told",
        "warm", "farm", "harm", "charm",
        "word", "cord", "ford", "lord",
        "work", "fork", "pork", "cork",
        "love", "dove", "cove", "move", "wove",
        "hate", "date", "fate", "gate", "late", "mate", "rate",
        "head", "bead", "dead", "lead", "read",
        "heat", "beat", "feat", "meat", "neat", "peat", "seat",
    };

    // ═══════════════════════════════════════════════════════════════════════════
    // Indexing Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void BuildIndex_SetsIsIndexedToTrue()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner, new PerformantDictionaryConfig { AutoIndex = false });
        
        Assert.False(dict.IsIndexed);
        
        dict.BuildIndex();
        
        Assert.True(dict.IsIndexed);
    }

    [Fact]
    public void BuildIndex_EnablesFastLengthLookup()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var threeLetterWords = dict.GetByLength(3).ToList();
        
        Assert.NotEmpty(threeLetterWords);
        Assert.All(threeLetterWords, w => Assert.Equal(3, w.Length));
    }

    [Fact]
    public async Task BuildIndexAsync_WorksCorrectly()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner, new PerformantDictionaryConfig { AutoIndex = false });
        
        await dict.BuildIndexAsync();
        
        Assert.True(dict.IsIndexed);
    }

    [Fact]
    public void BuildIndex_ReportsProgress()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner, new PerformantDictionaryConfig { AutoIndex = false });
        var progressValues = new List<float>();
        
        dict.BuildIndex(new IndexingOptions { OnProgress = p => progressValues.Add(p) });
        
        Assert.NotEmpty(progressValues);
        Assert.Equal(1.0f, progressValues.Last(), 0.01f);
    }

    [Fact]
    public void ClearIndex_RemovesIndexes()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        Assert.True(dict.IsIndexed);
        
        dict.ClearIndex();
        
        Assert.False(dict.IsIndexed);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Caching Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Caching_IsEnabledByDefault()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        Assert.True(dict.CachingEnabled);
    }

    [Fact]
    public void CachingEnabled_CanBeToggled()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        dict.CachingEnabled = false;
        Assert.False(dict.CachingEnabled);
        Assert.Equal(0, dict.CacheCount);
        
        dict.CachingEnabled = true;
        Assert.True(dict.CachingEnabled);
    }

    [Fact]
    public void GetNeighbors_CachesResults()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        _ = dict.GetNeighbors("cat", 1).ToList();
        
        Assert.True(dict.CacheCount > 0);
    }

    [Fact]
    public void ClearCache_RemovesCachedData()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        _ = dict.GetNeighbors("cat", 1).ToList();
        Assert.True(dict.CacheCount > 0);
        
        dict.ClearCache();
        
        Assert.Equal(0, dict.CacheCount);
    }

    [Fact]
    public void WarmUp_PopulatesCache()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        dict.ClearCache();
        
        dict.WarmUp(new[] { "cat", "dog", "hat" });
        
        Assert.True(dict.CacheCount > 0);
    }

    [Fact]
    public async Task WarmUpAsync_PopulatesCache()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        dict.ClearCache();
        
        await dict.WarmUpAsync(new[] { "cat", "dog" });
        
        Assert.True(dict.CacheCount > 0);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Neighbor Search Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GetNeighbors_FindsCorrectNeighbors()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var neighbors = dict.GetNeighbors("cat", 1).ToList();
        
        Assert.Contains("bat", neighbors);
        Assert.Contains("hat", neighbors);
        Assert.Contains("car", neighbors);
        Assert.Contains("can", neighbors);
        Assert.DoesNotContain("dog", neighbors);
    }

    [Fact]
    public void GetNeighbors_UsesIndex_WhenAvailable()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        // Indexed lookup should work
        var neighbors = dict.GetNeighbors("cat", 1).ToList();
        
        Assert.NotEmpty(neighbors);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Configuration Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Config_AutoIndex_IndexesOnConstruction()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        
        var dict = new PerformantDictionary(inner, new PerformantDictionaryConfig { AutoIndex = true });
        
        Assert.True(dict.IsIndexed);
    }

    [Fact]
    public void Config_AutoIndex_False_DoesNotIndex()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        
        var dict = new PerformantDictionary(inner, new PerformantDictionaryConfig { AutoIndex = false });
        
        Assert.False(dict.IsIndexed);
    }

    [Fact]
    public void Config_Presets_HaveSensibleDefaults()
    {
        Assert.True(PerformantDictionaryConfig.Default.AutoIndex);
        Assert.True(PerformantDictionaryConfig.Default.EnableCaching);
        
        Assert.False(PerformantDictionaryConfig.Fast.AutoIndex);
        Assert.True(PerformantDictionaryConfig.Fast.EnableCaching);
        
        Assert.True(PerformantDictionaryConfig.Quality.AutoIndex);
        Assert.True(PerformantDictionaryConfig.Quality.MaxCacheSize > PerformantDictionaryConfig.Default.MaxCacheSize);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // IWordDictionary Delegation Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Contains_DelegatesToInner()
    {
        var inner = new HashSetDictionary(new[] { "test", "word" }, "Inner", "en", "US");
        var dict = new PerformantDictionary(inner);
        
        Assert.True(dict.Contains("test"));
        Assert.False(dict.Contains("missing"));
    }

    [Fact]
    public void Properties_DelegateToInner()
    {
        var inner = new HashSetDictionary(new[] { "a", "b", "c" }, "Inner", "en", "US");
        var dict = new PerformantDictionary(inner);
        
        Assert.Equal("Inner (Performant)", dict.Name);
        Assert.Equal("en", dict.Language);
        Assert.Equal("US", dict.Region);
        Assert.Equal(3, dict.Count);
    }
}
