using TextInterpolation.Core.Dictionaries;
using Xunit;

namespace TextInterpolation.Tests.Dictionaries;

/// <summary>
/// Tests for dictionary providers that load from various file formats.
/// </summary>
public class DictionaryProviderTests : IDisposable
{
    private readonly string _testDataDir;

    public DictionaryProviderTests()
    {
        _testDataDir = Path.Combine(Path.GetTempPath(), "DictionaryProviderTests_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_testDataDir);
    }

    void IDisposable.Dispose()
    {
        if (Directory.Exists(_testDataDir))
            Directory.Delete(_testDataDir, recursive: true);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // PlainTextDictionaryProvider Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void PlainText_LoadsOneWordPerLine()
    {
        var path = CreateTestFile("words.txt", "apple\nbanana\ncherry\n");
        var provider = new PlainTextDictionaryProvider();
        
        var dict = provider.Load(path);
        
        Assert.Equal(3, dict.Count);
        Assert.True(dict.Contains("apple"));
        Assert.True(dict.Contains("banana"));
        Assert.True(dict.Contains("cherry"));
    }

    [Fact]
    public void PlainText_SkipsEmptyLinesAndComments()
    {
        var path = CreateTestFile("words.txt", "apple\n\n# This is a comment\nbanana\n   \ncherry");
        var provider = new PlainTextDictionaryProvider();
        
        var dict = provider.Load(path);
        
        Assert.Equal(3, dict.Count);
    }

    [Fact]
    public void PlainText_NormalizesToLowercase_ByDefault()
    {
        var path = CreateTestFile("words.txt", "Apple\nBANANA\nCherry");
        var provider = new PlainTextDictionaryProvider();
        
        var dict = provider.Load(path);
        
        Assert.True(dict.Contains("apple"));
        Assert.True(dict.Contains("APPLE")); // Case insensitive lookup
    }

    [Fact]
    public void PlainText_ParsesLanguageFromFilename()
    {
        var path = CreateTestFile("en_US.txt", "hello\nworld");
        var provider = new PlainTextDictionaryProvider();
        
        var dict = provider.Load(path);
        
        Assert.Equal("en", dict.Language);
        Assert.Equal("US", dict.Region);
    }

    [Fact]
    public void PlainText_AppliesLengthFilters()
    {
        var path = CreateTestFile("words.txt", "a\nab\nabc\nabcd\nabcde");
        var provider = new PlainTextDictionaryProvider();
        
        var dict = provider.Load(path, new DictionaryLoadOptions
        {
            MinWordLength = 2,
            MaxWordLength = 4
        });
        
        Assert.Equal(3, dict.Count);
        Assert.False(dict.Contains("a"));
        Assert.True(dict.Contains("ab"));
        Assert.True(dict.Contains("abcd"));
        Assert.False(dict.Contains("abcde"));
    }

    [Fact]
    public void PlainText_CanLoad_ReturnsFalse_ForTabSeparated()
    {
        var path = CreateTestFile("phonetic.txt", "hello\thəˈloʊ\nworld\twɜːld");
        var provider = new PlainTextDictionaryProvider();
        
        Assert.False(provider.CanLoad(path));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // PhoneticDictionaryProvider Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Phonetic_LoadsWordAndIpa()
    {
        var path = CreateTestFile("phonetic.txt", "hello\thəˈloʊ\nworld\twɜːld\ntest\ttɛst");
        var provider = new PhoneticDictionaryProvider();
        
        var dict = provider.Load(path) as IPhoneticDictionary;
        
        Assert.NotNull(dict);
        Assert.Equal(3, dict.Count);
        Assert.True(dict.Contains("hello"));
    }

    [Fact]
    public void Phonetic_GetPronunciations_ReturnsIpa()
    {
        var path = CreateTestFile("phonetic.txt", "hello\thəˈloʊ\nworld\twɜːld");
        var provider = new PhoneticDictionaryProvider();
        
        var dict = provider.Load(path) as IPhoneticDictionary;
        
        var pronunciations = dict!.GetPronunciations("hello");
        Assert.Single(pronunciations);
        Assert.Equal("həˈloʊ", pronunciations[0]);
    }

    [Fact]
    public void Phonetic_HandlesMultiplePronunciations()
    {
        // "read" can be /riːd/ (present) or /rɛd/ (past)
        var path = CreateTestFile("phonetic.txt", "read\triːd\nread\trɛd\nother\tʌðər");
        var provider = new PhoneticDictionaryProvider();
        
        var dict = provider.Load(path) as IPhoneticDictionary;
        
        var pronunciations = dict!.GetPronunciations("read");
        Assert.Equal(2, pronunciations.Count);
        Assert.Contains("riːd", pronunciations);
        Assert.Contains("rɛd", pronunciations);
    }

    [Fact]
    public void Phonetic_HasPronunciation_ReturnsCorrectly()
    {
        var path = CreateTestFile("phonetic.txt", "hello\thəˈloʊ");
        var provider = new PhoneticDictionaryProvider();
        
        var dict = provider.Load(path) as IPhoneticDictionary;
        
        Assert.True(dict!.HasPronunciation("hello"));
        Assert.False(dict.HasPronunciation("missing"));
    }

    [Fact]
    public void Phonetic_CanLoad_ReturnsTrue_ForIpaContent()
    {
        var path = CreateTestFile("test.txt", "hello\thəˈloʊ\nworld\twɜːld\ntest\ttɛst");
        var provider = new PhoneticDictionaryProvider();
        
        Assert.True(provider.CanLoad(path));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // HunspellDictionaryProvider Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Hunspell_LoadsWordsFromDicFile()
    {
        // Hunspell format: first line is word count, then word/flags
        var path = CreateTestFile("test.dic", "5\napple/S\nbanana\ncherry/MS\ndate\nelderberry");
        var provider = new HunspellDictionaryProvider();
        
        var dict = provider.Load(path);
        
        Assert.Equal(5, dict.Count);
        Assert.True(dict.Contains("apple")); // Flags stripped
        Assert.True(dict.Contains("cherry"));
    }

    [Fact]
    public void Hunspell_StripsAffixFlags()
    {
        var path = CreateTestFile("test.dic", "3\ntest/SM\nword/P\nsimple");
        var provider = new HunspellDictionaryProvider();
        
        var dict = provider.Load(path);
        var words = dict.Words.ToList();
        
        Assert.Contains("test", words);
        Assert.Contains("word", words);
        Assert.Contains("simple", words);
        Assert.DoesNotContain("test/SM", words);
    }

    [Fact]
    public void Hunspell_ParsesLanguageFromFilename()
    {
        var path = CreateTestFile("de_AT.dic", "2\nhallo\nwelt");
        var provider = new HunspellDictionaryProvider();
        
        var dict = provider.Load(path);
        
        Assert.Equal("de", dict.Language);
        Assert.Equal("AT", dict.Region);
    }

    [Fact]
    public void Hunspell_CanLoad_ReturnsTrueOnlyForDic()
    {
        var dicPath = CreateTestFile("test.dic", "1\nword");
        var txtPath = CreateTestFile("test.txt", "word");
        var provider = new HunspellDictionaryProvider();
        
        Assert.True(provider.CanLoad(dicPath));
        Assert.False(provider.CanLoad(txtPath));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Helper Methods
    // ═══════════════════════════════════════════════════════════════════════════

    private string CreateTestFile(string filename, string content)
    {
        var path = Path.Combine(_testDataDir, filename);
        File.WriteAllText(path, content);
        return path;
    }
}

/// <summary>
/// Tests for the DictionaryRegistry that manages providers and caching.
/// </summary>
public class DictionaryRegistryTests : IDisposable
{
    private readonly string _testDataDir;
    private readonly DictionaryRegistry _registry;

    public DictionaryRegistryTests()
    {
        _testDataDir = Path.Combine(Path.GetTempPath(), "RegistryTests_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_testDataDir);
        _registry = new DictionaryRegistry();
        _registry.RegisterProvider(new PlainTextDictionaryProvider());
        _registry.RegisterProvider(new HunspellDictionaryProvider());
        _registry.RegisterProvider(new PhoneticDictionaryProvider());
    }

    void IDisposable.Dispose()
    {
        if (Directory.Exists(_testDataDir))
            Directory.Delete(_testDataDir, recursive: true);
    }

    [Fact]
    public void Load_AutoDetectsFormat()
    {
        var txtPath = CreateTestFile("words.txt", "apple\nbanana");
        var dicPath = CreateTestFile("words.dic", "2\napple\nbanana");
        
        var txt = _registry.Load(txtPath);
        var dic = _registry.Load(dicPath);
        
        Assert.Equal(2, txt.Count);
        Assert.Equal(2, dic.Count);
    }

    [Fact]
    public void Load_UsesCacheByDefault()
    {
        var path = CreateTestFile("cached.txt", "word");
        
        var dict1 = _registry.Load(path);
        var dict2 = _registry.Load(path);
        
        Assert.Same(dict1, dict2);
    }

    [Fact]
    public void Load_BypassesCache_WhenRequested()
    {
        var path = CreateTestFile("nocache.txt", "word");
        
        var dict1 = _registry.Load(path, useCache: true);
        var dict2 = _registry.Load(path, useCache: false);
        
        Assert.NotSame(dict1, dict2);
    }

    [Fact]
    public void LoadFolder_LoadsAllSupportedFiles()
    {
        CreateTestFile("en.txt", "hello\nworld");
        CreateTestFile("de.txt", "hallo\nwelt");
        CreateTestFile("readme.md", "This is not a dictionary"); // Should be ignored
        
        var dicts = _registry.LoadFolder(_testDataDir);
        
        Assert.Equal(2, dicts.Count);
    }

    [Fact]
    public void Combine_MergesDictionaries()
    {
        var dict1 = new HashSetDictionary(new[] { "a", "b" }, "D1");
        var dict2 = new HashSetDictionary(new[] { "c", "d" }, "D2");
        
        var combined = _registry.Combine(dict1, dict2);
        
        Assert.Equal(4, combined.Count);
        Assert.True(combined.Contains("a"));
        Assert.True(combined.Contains("d"));
    }

    [Fact]
    public void RegisterProvider_TakesPrecedence()
    {
        // Create a custom provider that always returns a specific dictionary
        var customProvider = new TestProvider();
        _registry.RegisterProvider(customProvider);
        
        var path = CreateTestFile("custom.test", "ignored");
        var dict = _registry.Load(path);
        
        Assert.Equal("CustomDict", dict.Name);
    }

    [Fact]
    public void ClearCache_RemovesCachedDictionaries()
    {
        var path = CreateTestFile("test.txt", "word");
        var dict1 = _registry.Load(path);
        
        _registry.ClearCache();
        
        var dict2 = _registry.Load(path);
        Assert.NotSame(dict1, dict2);
    }

    [Fact]
    public void FindProvider_ReturnsCorrectProvider()
    {
        var path = CreateTestFile("test.dic", "1\nword");
        
        var provider = _registry.FindProvider(path);
        
        Assert.IsType<HunspellDictionaryProvider>(provider);
    }

    private string CreateTestFile(string filename, string content)
    {
        var path = Path.Combine(_testDataDir, filename);
        File.WriteAllText(path, content);
        return path;
    }

    private class TestProvider : IWordDictionaryProvider
    {
        public string Name => "Test Provider";
        public IReadOnlyList<string> SupportedExtensions => new[] { ".test" };
        public bool CanLoad(string path) => Path.GetExtension(path) == ".test";
        public IWordDictionary Load(string path, DictionaryLoadOptions? options = null)
            => new HashSetDictionary(new[] { "custom" }, "CustomDict");
        public Task<IWordDictionary> LoadAsync(string path, DictionaryLoadOptions? options = null, CancellationToken ct = default)
            => Task.FromResult(Load(path, options));
    }
}
