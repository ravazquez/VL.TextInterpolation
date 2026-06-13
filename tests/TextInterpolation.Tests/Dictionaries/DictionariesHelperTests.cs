using TextInterpolation.Core.Dictionaries;
using Xunit;

// Alias to avoid namespace collision
using DictHelpers = TextInterpolation.Core.Dictionaries.Dictionaries;

namespace TextInterpolation.Tests.Dictionaries;

/// <summary>
/// Tests for the static Dictionaries helper class.
/// </summary>
public class DictionariesHelperTests : IDisposable
{
    private readonly string _testDataDir;

    public DictionariesHelperTests()
    {
        _testDataDir = Path.Combine(Path.GetTempPath(), "DictionariesTests_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_testDataDir);
    }

    void IDisposable.Dispose()
    {
        if (Directory.Exists(_testDataDir))
            Directory.Delete(_testDataDir, recursive: true);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Creation Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Empty_ReturnsEmptyDictionary()
    {
        var dict = DictHelpers.Empty();
        
        Assert.Equal(0, dict.Count);
        Assert.False(dict.Contains("anything"));
    }

    [Fact]
    public void Empty_AcceptsLanguageAndRegion()
    {
        var dict = DictHelpers.Empty("en", "US");
        
        Assert.Equal("en", dict.Language);
        Assert.Equal("US", dict.Region);
    }

    [Fact]
    public void FromWords_CreatesWorkingDictionary()
    {
        var dict = DictHelpers.FromWords(new[] { "hello", "world" }, "Test");
        
        Assert.Equal(2, dict.Count);
        Assert.True(dict.Contains("hello"));
        Assert.Equal("Test", dict.Name);
    }

    [Fact]
    public void FromSpread_CreatesFromParams()
    {
        var dict = DictHelpers.FromSpread("a", "b", "c");
        
        Assert.Equal(3, dict.Count);
        Assert.True(dict.Contains("a"));
        Assert.True(dict.Contains("b"));
        Assert.True(dict.Contains("c"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Loading Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Load_LoadsFromFile()
    {
        var path = CreateTestFile("test.txt", "apple\nbanana\ncherry");
        
        var dict = DictHelpers.Load(path);
        
        Assert.Equal(3, dict.Count);
    }

    [Fact]
    public void LoadFolder_LoadsMultipleFiles()
    {
        CreateTestFile("en.txt", "hello\nworld");
        CreateTestFile("de.txt", "hallo\nwelt");
        
        var dicts = DictHelpers.LoadFolder(_testDataDir);
        
        Assert.Equal(2, dicts.Count);
    }

    [Fact]
    public void LoadFolderCombined_MergesAllFiles()
    {
        CreateTestFile("a.txt", "one\ntwo");
        CreateTestFile("b.txt", "three\nfour");
        
        var dict = DictHelpers.LoadFolderCombined(_testDataDir);
        
        Assert.Equal(4, dict.Count);
        Assert.True(dict.Contains("one"));
        Assert.True(dict.Contains("four"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Combination Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Combine_MergesDictionaries()
    {
        var d1 = DictHelpers.FromWords(new[] { "a", "b" });
        var d2 = DictHelpers.FromWords(new[] { "c", "d" });
        
        var combined = DictHelpers.Combine(d1, d2);
        
        Assert.Equal(4, combined.Count);
    }

    [Fact]
    public void Combine_DeduplicatesWords()
    {
        var d1 = DictHelpers.FromWords(new[] { "a", "b", "c" });
        var d2 = DictHelpers.FromWords(new[] { "b", "c", "d" });
        
        var combined = DictHelpers.Combine(d1, d2);
        
        Assert.Equal(4, combined.Count); // a, b, c, d
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Filtering Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void FilterByLength_ReturnsCorrectWords()
    {
        var source = DictHelpers.FromWords(new[] { "a", "bb", "ccc", "dddd" });
        
        var filtered = DictHelpers.FilterByLength(source, 3);
        
        Assert.Equal(1, filtered.Count);
        Assert.True(filtered.Contains("ccc"));
    }

    [Fact]
    public void Filter_AppliesPredicate()
    {
        var source = DictHelpers.FromWords(new[] { "apple", "apricot", "banana", "cherry" });
        
        var filtered = DictHelpers.Filter(source, w => w.StartsWith("a"));
        
        Assert.Equal(2, filtered.Count);
        Assert.True(filtered.Contains("apple"));
        Assert.True(filtered.Contains("apricot"));
        Assert.False(filtered.Contains("banana"));
    }

    [Fact]
    public void Subtract_RemovesWords()
    {
        var source = DictHelpers.FromWords(new[] { "good", "bad", "ugly", "nice" });
        var toRemove = DictHelpers.FromWords(new[] { "bad", "ugly" });
        
        var result = DictHelpers.Subtract(source, toRemove);
        
        Assert.Equal(2, result.Count);
        Assert.True(result.Contains("good"));
        Assert.True(result.Contains("nice"));
        Assert.False(result.Contains("bad"));
    }

    [Fact]
    public void Intersect_FindsCommonWords()
    {
        var d1 = DictHelpers.FromWords(new[] { "a", "b", "c", "d" });
        var d2 = DictHelpers.FromWords(new[] { "b", "c", "d", "e" });
        var d3 = DictHelpers.FromWords(new[] { "c", "d", "e", "f" });
        
        var intersection = DictHelpers.Intersect(new[] { d1, d2, d3 });
        
        Assert.Equal(2, intersection.Count);
        Assert.True(intersection.Contains("c"));
        Assert.True(intersection.Contains("d"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Performance Wrapper Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void MakePerformant_WrapsWithPerformanceFeatures()
    {
        var source = DictHelpers.FromWords(new[] { "cat", "bat", "hat" });
        
        var performant = DictHelpers.MakePerformant(source);
        
        Assert.IsType<PerformantDictionary>(performant);
        Assert.True(performant.IsIndexed);
    }

    [Fact]
    public void MakePerformant_AcceptsConfig()
    {
        var source = DictHelpers.FromWords(new[] { "cat", "bat", "hat" });
        
        var performant = DictHelpers.MakePerformant(source, PerformantDictionaryConfig.Fast);
        
        Assert.False(performant.IsIndexed); // Fast config doesn't auto-index
    }

    [Fact]
    public void LoadPerformant_LoadsAndWraps()
    {
        var path = CreateTestFile("perf.txt", "cat\nbat\nhat\nrat");
        
        var dict = DictHelpers.LoadPerformant(path);
        
        Assert.IsType<PerformantDictionary>(dict);
        Assert.True(dict.Contains("cat"));
    }

    [Fact]
    public void LoadForPathfinding_UsesQualityConfig()
    {
        var path = CreateTestFile("path.txt", "cat\nbat\nhat\nrat\nmat");
        
        var dict = DictHelpers.LoadForPathfinding(path);
        
        Assert.True(dict.IsIndexed);
        Assert.True(dict.CachingEnabled);
    }

    [Fact]
    public void FromWordsPerformant_CreatesPerformantFromWords()
    {
        var words = new[] { "cat", "bat", "hat", "rat" };
        
        var dict = DictHelpers.FromWordsPerformant(words, "TestDict");
        
        Assert.IsType<PerformantDictionary>(dict);
        Assert.Equal(4, dict.Count);
        Assert.Contains("Performant", dict.Name);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private string CreateTestFile(string filename, string content)
    {
        var path = Path.Combine(_testDataDir, filename);
        File.WriteAllText(path, content);
        return path;
    }
}

/// <summary>
/// Tests for indexing and pathfinding options/presets.
/// </summary>
public class OptionsAndPresetsTests
{
    [Fact]
    public void IndexingOptions_DefaultHasAllIndexes()
    {
        var opts = IndexingOptions.Default;
        
        Assert.True(opts.BuildBigramIndex);
        Assert.True(opts.BuildPrefixIndex);
        Assert.True(opts.BuildLengthIndex);
    }

    [Fact]
    public void IndexingOptions_MinimalHasOnlyLength()
    {
        var opts = IndexingOptions.Minimal;
        
        Assert.False(opts.BuildBigramIndex);
        Assert.False(opts.BuildPrefixIndex);
        Assert.True(opts.BuildLengthIndex);
    }

    [Fact]
    public void PathfindingOptions_DefaultHasSensibleValues()
    {
        var opts = PathfindingOptions.Default;
        
        Assert.True(opts.MaxSteps > 0);
        Assert.True(opts.BeamWidth > 0);
        Assert.True(opts.MaxNeighbors > 0);
        Assert.True(opts.BidirectionalSearch);
    }

    [Fact]
    public void PathfindingOptions_FastHasReducedValues()
    {
        var fast = PathfindingOptions.Fast;
        var def = PathfindingOptions.Default;
        
        Assert.True(fast.MaxSteps <= def.MaxSteps);
        Assert.True(fast.BeamWidth <= def.BeamWidth);
        Assert.True(fast.MaxNeighbors <= def.MaxNeighbors);
    }

    [Fact]
    public void PathfindingOptions_QualityHasIncreasedValues()
    {
        var quality = PathfindingOptions.Quality;
        var def = PathfindingOptions.Default;
        
        Assert.True(quality.MaxSteps >= def.MaxSteps);
        Assert.True(quality.BeamWidth >= def.BeamWidth);
        Assert.True(quality.MaxNeighbors >= def.MaxNeighbors);
    }

    [Fact]
    public void DictionaryPerformanceConfig_LerpInterpolates()
    {
        var fast = DictionaryPerformanceConfig.Fast;
        var quality = DictionaryPerformanceConfig.Quality;
        
        var mid = DictionaryPerformanceConfig.Lerp(fast, quality, 0.5f);
        
        Assert.True(mid.MaxNeighborCandidates > fast.MaxNeighborCandidates);
        Assert.True(mid.MaxNeighborCandidates < quality.MaxNeighborCandidates);
    }

    [Fact]
    public void DictionaryPerformanceConfig_WithScale_Scales()
    {
        var config = DictionaryPerformanceConfig.Default;
        
        var doubled = config.WithScale(2.0f);
        var halved = config.WithScale(0.5f);
        
        Assert.True(doubled.MaxNeighborCandidates > config.MaxNeighborCandidates);
        Assert.True(halved.MaxNeighborCandidates < config.MaxNeighborCandidates);
    }

    [Fact]
    public void DictionaryPerformanceConfig_ClampsValues()
    {
        var config = new DictionaryPerformanceConfig
        {
            MaxNeighborCandidates = -100, // Should clamp to 100
            BeamWidth = 999999 // Should clamp to 100
        };
        
        Assert.Equal(100, config.MaxNeighborCandidates);
        Assert.Equal(100, config.BeamWidth);
    }
}
