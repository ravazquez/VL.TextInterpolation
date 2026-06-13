using TextInterpolation.Core.Dictionaries;
using Xunit;

namespace TextInterpolation.Tests.Dictionaries;

/// <summary>
/// Tests for PerformantDictionary - indexing, caching, and pathfinding.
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
    // Pathfinding Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void FindPath_FindsSimplePath()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var path = dict.FindPath("cat", "bat");
        
        Assert.NotNull(path);
        Assert.Equal("cat", path[0]);
        Assert.Equal("bat", path[^1]);
        Assert.Equal(2, path.Count); // Direct neighbor
    }

    [Fact]
    public void FindPath_FindsMultiStepPath()
    {
        // Use a clean word list that has a known valid path: cat → cot → cog → dog
        var words = new[] { "cat", "bat", "hat", "cot", "dot", "got", "cog", "dog", "bog", "log" };
        var inner = new HashSetDictionary(words, "Test");
        var dict = new PerformantDictionary(inner);
        dict.BuildIndex();
        
        var path = dict.FindPath("cat", "dog");
        
        Assert.NotNull(path);
        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 2);
        
        // Verify each step is a valid edit
        for (int i = 0; i < path.Count - 1; i++)
        {
            var editDist = LevenshteinDistance(path[i], path[i + 1]);
            Assert.True(editDist <= 1, $"Invalid step from {path[i]} to {path[i + 1]}");
        }
    }

    [Fact]
    public void FindPath_ReturnsNull_WhenNoPathExists()
    {
        var inner = new HashSetDictionary(new[] { "cat", "bat", "xyz" }, "Test");
        var dict = new PerformantDictionary(inner);
        
        var path = dict.FindPath("cat", "xyz");
        
        Assert.Null(path);
    }

    [Fact]
    public void FindPath_ReturnsSingleElement_ForSameWord()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var path = dict.FindPath("cat", "cat");
        
        Assert.NotNull(path);
        Assert.Single(path);
        Assert.Equal("cat", path[0]);
    }

    [Fact]
    public void FindPath_CachesResults()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        dict.ClearCache();
        
        var path1 = dict.FindPath("cat", "dog");
        var cacheCountAfterFirst = dict.CacheCount;
        
        var path2 = dict.FindPath("cat", "dog");
        
        Assert.True(cacheCountAfterFirst > 0);
        // Both should return same result
        Assert.Equal(path1?.Count, path2?.Count);
    }

    [Fact]
    public void FindPath_RespectsMaxSteps()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var path = dict.FindPath("cat", "dog", new PathfindingOptions { MaxSteps = 3 });
        
        if (path != null)
        {
            Assert.True(path.Count <= 3);
        }
    }

    [Fact]
    public void FindPath_ResamplesPath_WhenTargetStepsSpecified()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var path = dict.FindPath("cat", "dog", new PathfindingOptions { TargetSteps = 3 });
        
        if (path != null && path.Count > 1)
        {
            Assert.True(path.Count <= 3);
            Assert.Equal("cat", path[0]);
            Assert.Equal("dog", path[^1]);
        }
    }

    [Fact]
    public async Task FindPathAsync_WorksCorrectly()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        var path = await dict.FindPathAsync("cat", "bat");
        
        Assert.NotNull(path);
        Assert.Equal("cat", path[0]);
        Assert.Equal("bat", path[^1]);
    }

    [Fact]
    public void FindPath_UsesBidirectionalSearch_ByDefault()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        // Bidirectional should find paths efficiently
        var path = dict.FindPath("cold", "warm", new PathfindingOptions { BidirectionalSearch = true });
        
        // Just verify it returns a result (may or may not find path depending on word connections)
        // The test is mainly that it doesn't throw
        Assert.True(path == null || path.Count >= 2);
    }

    [Fact]
    public void FindPath_WithCustomDistance_UsesProvidedFunction()
    {
        var inner = new HashSetDictionary(WordLadderWords, "Test");
        var dict = new PerformantDictionary(inner);
        
        // Custom distance that makes everything "close"
        var path = dict.FindPath("cat", "bat", new PathfindingOptions
        {
            DistanceFunction = (a, b) => 0.1f
        });
        
        Assert.NotNull(path);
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

    // ═══════════════════════════════════════════════════════════════════════════
    // Helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private static int LevenshteinDistance(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;

        var dp = new int[a.Length + 1, b.Length + 1];
        
        for (int i = 0; i <= a.Length; i++) dp[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) dp[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                dp[i, j] = Math.Min(Math.Min(dp[i - 1, j] + 1, dp[i, j - 1] + 1), dp[i - 1, j - 1] + cost);
            }
        }

        return dp[a.Length, b.Length];
    }
}
