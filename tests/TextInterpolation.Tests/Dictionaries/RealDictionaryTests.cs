using VL.TextInterpolation.Dictionaries;
using Xunit;
using Xunit.Abstractions;

namespace TextInterpolation.Tests.Dictionaries;

/// <summary>
/// Tests using real-world dictionaries downloaded from the internet.
/// These tests verify our dictionary infrastructure works with actual data.
/// </summary>
public class RealDictionaryTests
{
    private readonly ITestOutputHelper _output;
    private static readonly string DictPath = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "Resources", "Dictionaries");
    private static readonly string IpaPath = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data", "ipa-dict");

    public RealDictionaryTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Basic Loading Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void CanLoad_EnglishDictionary()
    {
        var path = Path.Combine(DictPath, "english-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} English words");
        Assert.True(dict.Count > 300000, "Should have 300k+ words");
        Assert.True(dict.Contains("hello"));
        Assert.True(dict.Contains("world"));
        Assert.True(dict.Contains("programming"));
    }

    [SkippableFact]
    public void CanLoad_GermanDictionary()
    {
        var path = Path.Combine(DictPath, "german-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} German words");
        Assert.True(dict.Count > 500000, "Should have 500k+ words");
        Assert.True(dict.Contains("hallo") || dict.Contains("Hallo"));
        Assert.True(dict.Contains("welt") || dict.Contains("Welt"));
    }

    [SkippableFact]
    public void CanLoad_FrenchDictionary()
    {
        var path = Path.Combine(DictPath, "french-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} French words");
        Assert.True(dict.Count > 100000, "Should have 100k+ words");
        Assert.True(dict.Contains("bonjour") || dict.Contains("Bonjour"));
        Assert.True(dict.Contains("monde") || dict.Contains("Monde"));
    }

    [SkippableFact]
    public void CanLoad_SpanishDictionary()
    {
        var path = Path.Combine(DictPath, "spanish-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} Spanish words");
        Assert.True(dict.Count > 500000, "Should have 500k+ words");
        Assert.True(dict.Contains("hola") || dict.Contains("Hola"));
        Assert.True(dict.Contains("mundo") || dict.Contains("Mundo"));
    }

    [SkippableFact]
    public void CanLoad_DutchDictionary()
    {
        var path = Path.Combine(DictPath, "dutch-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} Dutch words");
        Assert.True(dict.Count > 300000, "Should have 300k+ words");
    }

    [SkippableFact]
    public void CanLoad_RussianDictionary()
    {
        var path = Path.Combine(DictPath, "russian-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} Russian words");
        // 100k words from hingston/russian (UTF-8)
        Assert.True(dict.Count > 50000, "Should have 50k+ Russian words");
        
        // Sample Russian words
        var sample = dict.Words.Take(5).ToList();
        _output.WriteLine($"Sample words: {string.Join(", ", sample)}");
    }

    [SkippableFact]
    public void CanLoad_ItalianDictionary()
    {
        var path = Path.Combine(DictPath, "italian-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} Italian words");
        Assert.True(dict.Count > 200000, "Should have 200k+ Italian words");
        Assert.True(dict.Contains("ciao") || dict.Contains("Ciao"));
        Assert.True(dict.Contains("mondo") || dict.Contains("Mondo"));
    }

    [SkippableFact]
    public void CanLoad_PortugueseDictionary()
    {
        var path = Path.Combine(DictPath, "portuguese-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var dict = provider.Load(path);

        _output.WriteLine($"Loaded {dict.Count:N0} Portuguese words");
        Assert.True(dict.Count > 500000, "Should have 500k+ Portuguese words");
        Assert.True(dict.Contains("mundo") || dict.Contains("Mundo"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // IPA/Phonetic Dictionary Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void CanLoad_EnglishIpaDictionary()
    {
        var path = Path.Combine(IpaPath, "en_US.txt");
        Skip.IfNot(File.Exists(path), "IPA dictionary not found");

        var provider = new PhoneticDictionaryProvider();
        Assert.True(provider.CanLoad(path));
        
        var dict = provider.Load(path) as IPhoneticDictionary;
        Assert.NotNull(dict);

        _output.WriteLine($"Loaded {dict.Count:N0} English words with IPA");
        Assert.True(dict.Count > 100000);
        
        var helloIpa = dict.GetPronunciations("hello");
        _output.WriteLine($"hello = {string.Join(", ", helloIpa)}");
        Assert.NotEmpty(helloIpa);
        Assert.Contains("ˈ", helloIpa[0]); // Should have stress marker
    }

    [SkippableFact]
    public void CanLoad_GermanIpaDictionary()
    {
        var path = Path.Combine(IpaPath, "de.txt");
        Skip.IfNot(File.Exists(path), "IPA dictionary not found");

        var provider = new PhoneticDictionaryProvider();
        var dict = provider.Load(path) as IPhoneticDictionary;
        Assert.NotNull(dict);

        _output.WriteLine($"Loaded {dict.Count:N0} German words with IPA");
        Assert.True(dict.Count > 500000);
    }

    [SkippableFact]
    public void CanLoad_SpanishIpaDictionary()
    {
        var path = Path.Combine(IpaPath, "es_ES.txt");
        Skip.IfNot(File.Exists(path), "IPA dictionary not found");

        var provider = new PhoneticDictionaryProvider();
        var dict = provider.Load(path) as IPhoneticDictionary;
        Assert.NotNull(dict);

        _output.WriteLine($"Loaded {dict.Count:N0} Spanish words with IPA");
        Assert.True(dict.Count > 500000);
    }

    [SkippableFact]
    public void CanLoad_FrenchIpaDictionary()
    {
        var path = Path.Combine(IpaPath, "fr_FR.txt");
        Skip.IfNot(File.Exists(path), "IPA dictionary not found");

        var provider = new PhoneticDictionaryProvider();
        var dict = provider.Load(path) as IPhoneticDictionary;
        Assert.NotNull(dict);

        _output.WriteLine($"Loaded {dict.Count:N0} French words with IPA");
        Assert.True(dict.Count > 200000);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Performance/Indexing Tests with Real Data
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void PerformantDictionary_IndexesLargeDictionary()
    {
        var path = Path.Combine(DictPath, "common-english-10k.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var inner = provider.Load(path);
        
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var performant = new PerformantDictionary(inner, PerformantDictionaryConfig.Default);
        performant.BuildIndex();
        sw.Stop();

        _output.WriteLine($"Indexed {performant.Count:N0} words in {sw.ElapsedMilliseconds}ms");
        Assert.True(performant.IsIndexed);
        Assert.True(sw.ElapsedMilliseconds < 5000, "Indexing should complete in under 5s");
    }

    [SkippableFact]
    public void PerformantDictionary_FindsNeighbors_RealWords()
    {
        var path = Path.Combine(DictPath, "common-english-10k.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var inner = provider.Load(path);
        var performant = new PerformantDictionary(inner);
        performant.BuildIndex();

        var neighbors = performant.GetNeighbors("cat", 1).ToList();
        _output.WriteLine($"Neighbors of 'cat': {string.Join(", ", neighbors.Take(20))}");
        
        Assert.NotEmpty(neighbors);
        // Should find common words like "bat", "car", "can", etc.
        Assert.Contains(neighbors, n => n == "car" || n == "can" || n == "bat" || n == "hat");
    }

    [SkippableFact]
    public void PerformantDictionary_FindsWordLadderPath_RealWords()
    {
        var path = Path.Combine(DictPath, "common-english-10k.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var inner = provider.Load(path);
        var performant = new PerformantDictionary(inner, PerformantDictionaryConfig.Quality);
        performant.BuildIndex();

        // Classic word ladder: cat -> dog
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var path1 = performant.FindPath("cat", "dog", PathfindingOptions.Quality);
        sw.Stop();

        if (path1 != null)
        {
            _output.WriteLine($"cat → dog ({sw.ElapsedMilliseconds}ms): {string.Join(" → ", path1)}");
            Assert.Equal("cat", path1[0]);
            Assert.Equal("dog", path1[^1]);
        }
        else
        {
            _output.WriteLine($"No path found from cat to dog (expected if words missing)");
        }

        // Another classic: head -> tail
        var path2 = performant.FindPath("head", "tail");
        if (path2 != null)
        {
            _output.WriteLine($"head → tail: {string.Join(" → ", path2)}");
            Assert.Equal("head", path2[0]);
            Assert.Equal("tail", path2[^1]);
        }

        // cold -> warm (classic!)
        var path3 = performant.FindPath("cold", "warm");
        if (path3 != null)
        {
            _output.WriteLine($"cold → warm: {string.Join(" → ", path3)}");
            Assert.Equal("cold", path3[0]);
            Assert.Equal("warm", path3[^1]);
        }
    }

    [SkippableFact]
    public void PerformantDictionary_GermanWordLadder()
    {
        var path = Path.Combine(DictPath, "german-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var inner = provider.Load(path);
        
        // Filter to reasonable length words for pathfinding
        var filtered = new HashSetDictionary(
            inner.Words.Where(w => w.Length >= 3 && w.Length <= 6).Take(50000),
            "German-filtered", "de");
        
        var performant = new PerformantDictionary(filtered);
        performant.BuildIndex();

        _output.WriteLine($"Indexed {performant.Count:N0} German words");

        var neighbors = performant.GetNeighbors("hund", 1).Take(10).ToList();
        _output.WriteLine($"Neighbors of 'hund' (dog): {string.Join(", ", neighbors)}");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Registry Tests with Real Data
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void Registry_AutoDetectsFormat()
    {
        var txtPath = Path.Combine(DictPath, "english-words.txt");
        var ipaPath = Path.Combine(IpaPath, "en_US.txt");
        Skip.IfNot(File.Exists(txtPath) && File.Exists(ipaPath), "Dictionary files not found");

        var registry = DictionaryRegistry.Default;

        var plainDict = registry.Load(txtPath);
        _output.WriteLine($"Plain text: {plainDict.Count:N0} words, type: {plainDict.GetType().Name}");
        Assert.IsType<HashSetDictionary>(plainDict);

        var phoneticDict = registry.Load(ipaPath);
        _output.WriteLine($"Phonetic: {phoneticDict.Count:N0} words, type: {phoneticDict.GetType().Name}");
        Assert.IsAssignableFrom<IPhoneticDictionary>(phoneticDict);
    }

    [SkippableFact]
    public void Registry_LoadsMultipleLanguages()
    {
        Skip.IfNot(Directory.Exists(DictPath), "Dictionary folder not found");

        var registry = DictionaryRegistry.Default;
        var loaded = new Dictionary<string, int>();

        foreach (var file in Directory.GetFiles(DictPath, "*.txt"))
        {
            try
            {
                var dict = registry.Load(file);
                var name = Path.GetFileNameWithoutExtension(file);
                loaded[name] = dict.Count;
                _output.WriteLine($"{name}: {dict.Count:N0} words");
            }
            catch (Exception ex)
            {
                _output.WriteLine($"Failed to load {file}: {ex.Message}");
            }
        }

        Assert.True(loaded.Count >= 5, "Should load at least 5 dictionaries");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Composite Dictionary Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void CompositeDictionary_CombinesMultipleLanguages()
    {
        var enPath = Path.Combine(DictPath, "common-english-10k.txt");
        var dePath = Path.Combine(DictPath, "german-words.txt");
        Skip.IfNot(File.Exists(enPath) && File.Exists(dePath), "Dictionary files not found");

        var provider = new PlainTextDictionaryProvider();
        var english = provider.Load(enPath);
        
        // Take subset of German for reasonable test size
        var germanAll = provider.Load(dePath);
        var german = new HashSetDictionary(germanAll.Words.Take(10000), "German-10k", "de");

        var combined = new CompositeDictionary(new[] { english, german }, "EN+DE");

        _output.WriteLine($"English: {english.Count:N0}");
        _output.WriteLine($"German subset: {german.Count:N0}");
        _output.WriteLine($"Combined: {combined.Count:N0}");

        Assert.True(combined.Contains("hello")); // English
        Assert.True(combined.Count >= english.Count);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Filtering Tests
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void FilteredDictionary_FiltersByLength()
    {
        var path = Path.Combine(DictPath, "english-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var full = provider.Load(path);

        // Filter to only 4-letter words for word games
        var fourLetter = new HashSetDictionary(
            full.Words.Where(w => w.Length == 4),
            "English-4letter");

        _output.WriteLine($"Full dictionary: {full.Count:N0}");
        _output.WriteLine($"4-letter words: {fourLetter.Count:N0}");

        Assert.True(fourLetter.Count > 5000);
        Assert.All(fourLetter.Words, w => Assert.Equal(4, w.Length));
        Assert.True(fourLetter.Contains("word"));
        Assert.True(fourLetter.Contains("game"));
    }

    [SkippableFact]
    public void FilteredDictionary_FiltersByPattern()
    {
        var path = Path.Combine(DictPath, "english-words.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var provider = new PlainTextDictionaryProvider();
        var full = provider.Load(path);

        // Words starting with "pre"
        var preWords = new HashSetDictionary(
            full.Words.Where(w => w.StartsWith("pre", StringComparison.OrdinalIgnoreCase)),
            "Pre-words");

        _output.WriteLine($"Words starting with 'pre': {preWords.Count:N0}");
        _output.WriteLine($"Examples: {string.Join(", ", preWords.Words.Take(10))}");

        Assert.True(preWords.Count > 100);
        Assert.True(preWords.Contains("prefix"));
        Assert.True(preWords.Contains("prevent"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Static Helpers Tests  
    // ═══════════════════════════════════════════════════════════════════════════

    [SkippableFact]
    public void StaticHelpers_LoadAndFilter()
    {
        var path = Path.Combine(DictPath, "common-english-10k.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        // Use the static Dictionaries helper class
        var dict = VL.TextInterpolation.Dictionaries.WordDictionaries.Load(path);
        Assert.Equal(10000, dict.Count);

        var filtered = VL.TextInterpolation.Dictionaries.WordDictionaries.FilterByLength(dict, 5);
        _output.WriteLine($"5-letter words: {filtered.Count:N0}");
        Assert.True(filtered.Count > 0);
        Assert.All(filtered.Words, w => Assert.Equal(5, w.Length));
    }

    [SkippableFact]
    public void StaticHelpers_MakePerformant()
    {
        var path = Path.Combine(DictPath, "common-english-10k.txt");
        Skip.IfNot(File.Exists(path), "Dictionary file not found");

        var performant = VL.TextInterpolation.Dictionaries.WordDictionaries.LoadPerformant(path);
        
        Assert.IsType<PerformantDictionary>(performant);
        Assert.True(performant.IsIndexed);
        Assert.Equal(10000, performant.Count);
    }
}
