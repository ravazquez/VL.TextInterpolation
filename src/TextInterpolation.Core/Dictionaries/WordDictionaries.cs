namespace VL.TextInterpolation.Dictionaries;

/// <summary>
/// Convenient static helpers for creating and loading dictionaries.
/// Designed for easy use in vvvv patches.
/// </summary>
public static class WordDictionaries
{
    /// <summary>
    /// Create an empty dictionary.
    /// </summary>
    public static IWordDictionary Empty(string? language = null, string? region = null)
        => new HashSetDictionary(Array.Empty<string>(), "Empty", language, region);

    /// <summary>
    /// Create a dictionary from a list of words.
    /// </summary>
    public static IWordDictionary FromWords(
        IEnumerable<string> words, 
        string name = "Custom",
        string? language = null, 
        string? region = null)
        => new HashSetDictionary(words, name, language, region);

    /// <summary>
    /// Create a dictionary from a spread of words (vvvv-friendly).
    /// </summary>
    public static IWordDictionary FromSpread(
        params string[] words)
        => new HashSetDictionary(words, "Spread Dictionary");

    /// <summary>
    /// Load a dictionary from a file (auto-detects format).
    /// </summary>
    public static IWordDictionary Load(string path, bool useCache = true)
        => DictionaryRegistry.Default.Load(path, useCache: useCache);

    /// <summary>
    /// Load a dictionary with custom options.
    /// </summary>
    public static IWordDictionary Load(string path, DictionaryLoadOptions options)
        => DictionaryRegistry.Default.Load(path, options);

    /// <summary>
    /// Load all dictionaries from a folder.
    /// </summary>
    public static IReadOnlyList<IWordDictionary> LoadFolder(
        string folderPath, 
        bool recursive = false)
        => DictionaryRegistry.Default.LoadFolder(
            folderPath, 
            searchOption: recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);

    /// <summary>
    /// Load and combine all dictionaries from a folder into one.
    /// </summary>
    public static IWordDictionary LoadFolderCombined(
        string folderPath, 
        bool recursive = false,
        string? name = null)
    {
        var dicts = LoadFolder(folderPath, recursive);
        return dicts.Count switch
        {
            0 => Empty(),
            1 => dicts[0],
            _ => Combine(dicts, name ?? Path.GetFileName(folderPath))
        };
    }

    /// <summary>
    /// Combine multiple dictionaries into one.
    /// </summary>
    public static IWordDictionary Combine(
        IEnumerable<IWordDictionary> dictionaries, 
        string? name = null)
        => DictionaryRegistry.Default.Combine(dictionaries, name);

    /// <summary>
    /// Combine multiple dictionaries into one (params overload).
    /// </summary>
    public static IWordDictionary Combine(params IWordDictionary[] dictionaries)
        => DictionaryRegistry.Default.Combine(dictionaries);

    /// <summary>
    /// Filter a dictionary to only include words of a specific length.
    /// Useful for word ladder optimization.
    /// </summary>
    public static IWordDictionary FilterByLength(
        IWordDictionary source, 
        int length,
        string? name = null)
    {
        var filtered = source.GetByLength(length);
        return new HashSetDictionary(
            filtered,
            name ?? $"{source.Name} (length={length})",
            source.Language,
            source.Region);
    }

    /// <summary>
    /// Filter a dictionary to only include words matching a predicate.
    /// </summary>
    public static IWordDictionary Filter(
        IWordDictionary source, 
        Func<string, bool> predicate,
        string? name = null)
    {
        var filtered = source.Words.Where(predicate);
        return new HashSetDictionary(
            filtered,
            name ?? $"{source.Name} (filtered)",
            source.Language,
            source.Region);
    }

    /// <summary>
    /// Create a dictionary that subtracts words from another dictionary.
    /// Useful for removing profanity or other unwanted words.
    /// </summary>
    public static IWordDictionary Subtract(
        IWordDictionary source, 
        IWordDictionary toRemove,
        string? name = null)
    {
        var removeSet = toRemove.Words.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var remaining = source.Words.Where(w => !removeSet.Contains(w));
        return new HashSetDictionary(
            remaining,
            name ?? $"{source.Name} (minus {toRemove.Name})",
            source.Language,
            source.Region);
    }

    /// <summary>
    /// Create a dictionary intersection (words that exist in all dictionaries).
    /// Useful for finding common vocabulary across languages/dialects.
    /// </summary>
    public static IWordDictionary Intersect(
        IEnumerable<IWordDictionary> dictionaries,
        string? name = null)
    {
        var dicts = dictionaries.ToList();
        if (dicts.Count == 0)
            return Empty();
        if (dicts.Count == 1)
            return dicts[0];

        var intersection = dicts[0].Words.ToHashSet(StringComparer.OrdinalIgnoreCase);
        
        foreach (var dict in dicts.Skip(1))
        {
            intersection.IntersectWith(dict.Words);
        }

        return new HashSetDictionary(
            intersection,
            name ?? $"Intersection ({string.Join(" ∩ ", dicts.Select(d => d.Name))})",
            null, // Can't determine language for intersection
            null);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // PERFORMANCE WRAPPERS
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Wrap a dictionary with performance features (indexing, caching, pathfinding).
    /// </summary>
    /// <param name="dictionary">Dictionary to wrap</param>
    /// <param name="config">Performance configuration (null = default)</param>
    public static PerformantDictionary MakePerformant(
        IWordDictionary dictionary,
        PerformantDictionaryConfig? config = null)
        => new PerformantDictionary(dictionary, config);

    /// <summary>
    /// Load a dictionary and immediately wrap it with performance features.
    /// </summary>
    public static PerformantDictionary LoadPerformant(
        string path,
        PerformantDictionaryConfig? config = null)
        => new PerformantDictionary(Load(path), config);

    /// <summary>
    /// Load a dictionary optimized for fast pathfinding.
    /// Builds indexes automatically and enables caching.
    /// </summary>
    public static PerformantDictionary LoadForPathfinding(string path)
        => new PerformantDictionary(Load(path), PerformantDictionaryConfig.Quality);

    /// <summary>
    /// Create a performant dictionary from words, ready for pathfinding.
    /// </summary>
    public static PerformantDictionary FromWordsPerformant(
        IEnumerable<string> words,
        string name = "Custom",
        PerformantDictionaryConfig? config = null)
        => new PerformantDictionary(FromWords(words, name), config);

    // ═══════════════════════════════════════════════════════════════════════════
    // REGISTRY
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Register a custom dictionary provider for new formats.
    /// </summary>
    public static void RegisterProvider(IWordDictionaryProvider provider)
        => DictionaryRegistry.Default.RegisterProvider(provider);

    /// <summary>
    /// Clear the dictionary cache to free memory.
    /// </summary>
    public static void ClearCache()
        => DictionaryRegistry.Default.ClearCache();
}
