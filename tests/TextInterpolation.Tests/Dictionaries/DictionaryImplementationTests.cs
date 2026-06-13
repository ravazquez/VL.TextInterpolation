using TextInterpolation.Core.Dictionaries;
using Xunit;

namespace TextInterpolation.Tests.Dictionaries;

/// <summary>
/// Tests for basic dictionary implementations.
/// </summary>
public class HashSetDictionaryTests
{
    [Fact]
    public void Contains_ReturnsTrue_ForExistingWord()
    {
        var dict = new HashSetDictionary(new[] { "apple", "banana", "cherry" }, "Test");
        
        Assert.True(dict.Contains("apple"));
        Assert.True(dict.Contains("APPLE")); // Case insensitive
        Assert.True(dict.Contains("Apple"));
    }

    [Fact]
    public void Contains_ReturnsFalse_ForMissingWord()
    {
        var dict = new HashSetDictionary(new[] { "apple", "banana" }, "Test");
        
        Assert.False(dict.Contains("orange"));
        Assert.False(dict.Contains(""));
    }

    [Fact]
    public void Count_ReturnsCorrectNumber()
    {
        var dict = new HashSetDictionary(new[] { "a", "b", "c", "d", "e" }, "Test");
        
        Assert.Equal(5, dict.Count);
    }

    [Fact]
    public void GetByLength_ReturnsWordsOfSpecifiedLength()
    {
        var dict = new HashSetDictionary(new[] { "a", "ab", "abc", "abcd", "xy", "xyz" }, "Test");
        
        var twoLetterWords = dict.GetByLength(2).ToList();
        
        Assert.Equal(2, twoLetterWords.Count);
        Assert.Contains("ab", twoLetterWords);
        Assert.Contains("xy", twoLetterWords);
    }

    [Fact]
    public void GetByLength_ReturnsEmpty_ForNoMatches()
    {
        var dict = new HashSetDictionary(new[] { "a", "ab", "abc" }, "Test");
        
        var result = dict.GetByLength(10).ToList();
        
        Assert.Empty(result);
    }

    [Fact]
    public void GetNeighbors_FindsEditDistance1Neighbors()
    {
        var dict = new HashSetDictionary(new[] { "cat", "bat", "car", "cut", "cot", "can", "dog" }, "Test");
        
        var neighbors = dict.GetNeighbors("cat", maxEditDistance: 1).ToList();
        
        Assert.Contains("bat", neighbors); // c->b
        Assert.Contains("car", neighbors); // t->r
        Assert.Contains("cut", neighbors); // a->u
        Assert.Contains("cot", neighbors); // a->o
        Assert.Contains("can", neighbors); // t->n
        Assert.DoesNotContain("cat", neighbors); // Self excluded
        Assert.DoesNotContain("dog", neighbors); // Too different
    }

    [Fact]
    public void GetNeighbors_RespectsMaxEditDistance()
    {
        var dict = new HashSetDictionary(new[] { "cat", "bat", "bar", "dog" }, "Test");
        
        var dist1 = dict.GetNeighbors("cat", maxEditDistance: 1).ToList();
        var dist2 = dict.GetNeighbors("cat", maxEditDistance: 2).ToList();
        
        Assert.Contains("bat", dist1);
        Assert.DoesNotContain("bar", dist1); // 2 edits: c->b, t->r
        Assert.Contains("bar", dist2);
    }

    [Fact]
    public void GetByPrefix_ReturnsMatchingWords()
    {
        var dict = new HashSetDictionary(new[] { "apple", "application", "apply", "banana", "app" }, "Test");
        
        var results = dict.GetByPrefix("app").ToList();
        
        Assert.Equal(4, results.Count);
        Assert.All(results, w => Assert.StartsWith("app", w, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void GetByPrefix_RespectsMaxResults()
    {
        var dict = new HashSetDictionary(Enumerable.Range(0, 100).Select(i => $"test{i}"), "Test");
        
        var results = dict.GetByPrefix("test", maxResults: 5).ToList();
        
        Assert.Equal(5, results.Count);
    }

    [Fact]
    public void Properties_AreSetCorrectly()
    {
        var dict = new HashSetDictionary(new[] { "word" }, "MyDict", "en", "US");
        
        Assert.Equal("MyDict", dict.Name);
        Assert.Equal("en", dict.Language);
        Assert.Equal("US", dict.Region);
    }
}

/// <summary>
/// Tests for composite dictionary that combines multiple dictionaries.
/// </summary>
public class CompositeDictionaryTests
{
    [Fact]
    public void Contains_ChecksAllDictionaries()
    {
        var dict1 = new HashSetDictionary(new[] { "apple", "banana" }, "Dict1");
        var dict2 = new HashSetDictionary(new[] { "cherry", "date" }, "Dict2");
        var composite = new CompositeDictionary(new[] { dict1, dict2 });
        
        Assert.True(composite.Contains("apple"));
        Assert.True(composite.Contains("cherry"));
        Assert.False(composite.Contains("elderberry"));
    }

    [Fact]
    public void Count_ReturnsCombinedCount()
    {
        var dict1 = new HashSetDictionary(new[] { "a", "b", "c" }, "Dict1");
        var dict2 = new HashSetDictionary(new[] { "d", "e" }, "Dict2");
        var composite = new CompositeDictionary(new[] { dict1, dict2 });
        
        Assert.Equal(5, composite.Count);
    }

    [Fact]
    public void Count_DeduplicatesOverlappingWords()
    {
        var dict1 = new HashSetDictionary(new[] { "a", "b", "c" }, "Dict1");
        var dict2 = new HashSetDictionary(new[] { "b", "c", "d" }, "Dict2"); // b, c overlap
        var composite = new CompositeDictionary(new[] { dict1, dict2 });
        
        Assert.Equal(4, composite.Count); // a, b, c, d
    }

    [Fact]
    public void GetNeighbors_CombinesFromAllDictionaries()
    {
        var dict1 = new HashSetDictionary(new[] { "cat", "bat" }, "Dict1");
        var dict2 = new HashSetDictionary(new[] { "car", "cap" }, "Dict2");
        var composite = new CompositeDictionary(new[] { dict1, dict2 });
        
        var neighbors = composite.GetNeighbors("cat", 1).ToList();
        
        Assert.Contains("bat", neighbors);
        Assert.Contains("car", neighbors);
        Assert.Contains("cap", neighbors);
    }

    [Fact]
    public void Language_IsInferred_WhenAllSame()
    {
        var dict1 = new HashSetDictionary(new[] { "a" }, "D1", "en", "US");
        var dict2 = new HashSetDictionary(new[] { "b" }, "D2", "en", "GB");
        var composite = new CompositeDictionary(new[] { dict1, dict2 });
        
        Assert.Equal("en", composite.Language);
        Assert.Null(composite.Region); // Different regions
    }

    [Fact]
    public void Dictionaries_Property_ExposesUnderlying()
    {
        var dict1 = new HashSetDictionary(new[] { "a" }, "Dict1");
        var dict2 = new HashSetDictionary(new[] { "b" }, "Dict2");
        var composite = new CompositeDictionary(new[] { dict1, dict2 });
        
        Assert.Equal(2, composite.Dictionaries.Count);
    }
}

/// <summary>
/// Tests for lazy-loaded dictionary wrapper.
/// </summary>
public class LazyDictionaryTests
{
    [Fact]
    public void IsLoaded_IsFalse_BeforeAccess()
    {
        var lazy = new LazyDictionary(() => new HashSetDictionary(new[] { "test" }, "Inner"));
        
        Assert.False(lazy.IsLoaded);
    }

    [Fact]
    public void IsLoaded_IsTrue_AfterAccess()
    {
        var lazy = new LazyDictionary(() => new HashSetDictionary(new[] { "test" }, "Inner"));
        
        _ = lazy.Contains("test");
        
        Assert.True(lazy.IsLoaded);
    }

    [Fact]
    public void Contains_LoadsAndDelegates()
    {
        var lazy = new LazyDictionary(() => new HashSetDictionary(new[] { "hello", "world" }, "Inner"));
        
        Assert.True(lazy.Contains("hello"));
        Assert.False(lazy.Contains("missing"));
    }

    [Fact]
    public void Factory_IsCalledOnlyOnce()
    {
        int callCount = 0;
        var lazy = new LazyDictionary(() =>
        {
            callCount++;
            return new HashSetDictionary(new[] { "test" }, "Inner");
        });
        
        _ = lazy.Contains("a");
        _ = lazy.Contains("b");
        _ = lazy.Count;
        
        Assert.Equal(1, callCount);
    }
}
