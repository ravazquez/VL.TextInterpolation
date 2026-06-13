using System.Collections.Concurrent;

namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Central registry for dictionary providers and loaded dictionaries.
/// Thread-safe and designed for use across the library.
/// </summary>
public sealed class DictionaryRegistry
{
    private readonly List<IWordDictionaryProvider> _providers = new();
    private readonly ConcurrentDictionary<string, IWordDictionary> _cache = new();
    private readonly object _providerLock = new();

    /// <summary>
    /// Singleton instance with default providers pre-registered.
    /// </summary>
    public static DictionaryRegistry Default { get; } = CreateDefault();

    private static DictionaryRegistry CreateDefault()
    {
        var registry = new DictionaryRegistry();
        
        // Register built-in providers in order of preference
        // Later registrations take precedence, so more specific providers go last
        registry.RegisterProvider(new PlainTextDictionaryProvider());
        registry.RegisterProvider(new HunspellDictionaryProvider());
        registry.RegisterProvider(new PhoneticDictionaryProvider()); // Highest priority for IPA files
        
        return registry;
    }

    /// <summary>
    /// All registered providers.
    /// </summary>
    public IReadOnlyList<IWordDictionaryProvider> Providers
    {
        get
        {
            lock (_providerLock)
            {
                return _providers.ToList();
            }
        }
    }

    /// <summary>
    /// Register a new dictionary provider. Providers registered later take precedence.
    /// </summary>
    public void RegisterProvider(IWordDictionaryProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        
        lock (_providerLock)
        {
            // Insert at beginning so newer providers take precedence
            _providers.Insert(0, provider);
        }
    }

    /// <summary>
    /// Unregister a provider by type.
    /// </summary>
    public bool UnregisterProvider<T>() where T : IWordDictionaryProvider
    {
        lock (_providerLock)
        {
            var provider = _providers.OfType<T>().FirstOrDefault();
            if (provider != null)
            {
                _providers.Remove(provider);
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Load a dictionary from a path, auto-detecting the format.
    /// Results are cached by path.
    /// </summary>
    public IWordDictionary Load(string path, DictionaryLoadOptions? options = null, bool useCache = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var cacheKey = GetCacheKey(path, options);
        
        if (useCache && _cache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var provider = FindProvider(path);
        if (provider == null)
        {
            throw new NotSupportedException(
                $"No provider found for '{path}'. Registered providers: {string.Join(", ", Providers.Select(p => p.Name))}");
        }

        var dictionary = provider.Load(path, options);
        
        if (useCache)
        {
            _cache[cacheKey] = dictionary;
        }
        
        return dictionary;
    }

    /// <summary>
    /// Asynchronously load a dictionary.
    /// </summary>
    public async Task<IWordDictionary> LoadAsync(
        string path, 
        DictionaryLoadOptions? options = null, 
        bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var cacheKey = GetCacheKey(path, options);
        
        if (useCache && _cache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var provider = FindProvider(path);
        if (provider == null)
        {
            throw new NotSupportedException(
                $"No provider found for '{path}'. Registered providers: {string.Join(", ", Providers.Select(p => p.Name))}");
        }

        var dictionary = await provider.LoadAsync(path, options, cancellationToken);
        
        if (useCache)
        {
            _cache[cacheKey] = dictionary;
        }
        
        return dictionary;
    }

    /// <summary>
    /// Load all dictionaries from a folder.
    /// </summary>
    public IReadOnlyList<IWordDictionary> LoadFolder(
        string folderPath, 
        DictionaryLoadOptions? options = null,
        SearchOption searchOption = SearchOption.TopDirectoryOnly)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        
        if (!Directory.Exists(folderPath))
        {
            throw new DirectoryNotFoundException($"Dictionary folder not found: {folderPath}");
        }

        var supportedExtensions = Providers
            .SelectMany(p => p.SupportedExtensions)
            .Distinct()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var files = Directory.EnumerateFiles(folderPath, "*.*", searchOption)
            .Where(f => supportedExtensions.Contains(Path.GetExtension(f)));

        var dictionaries = new List<IWordDictionary>();
        
        foreach (var file in files)
        {
            try
            {
                var dict = Load(file, options);
                dictionaries.Add(dict);
            }
            catch (Exception ex)
            {
                // Log but continue - some files might not be valid dictionaries
                System.Diagnostics.Debug.WriteLine($"Failed to load dictionary '{file}': {ex.Message}");
            }
        }

        return dictionaries;
    }

    /// <summary>
    /// Combine multiple dictionaries into one.
    /// </summary>
    public IWordDictionary Combine(params IWordDictionary[] dictionaries)
    {
        return Combine((IEnumerable<IWordDictionary>)dictionaries);
    }

    /// <summary>
    /// Combine multiple dictionaries into one.
    /// </summary>
    public IWordDictionary Combine(IEnumerable<IWordDictionary> dictionaries, string? name = null)
    {
        var dicts = dictionaries.ToList();
        
        if (dicts.Count == 0)
            throw new ArgumentException("At least one dictionary is required", nameof(dictionaries));
        
        if (dicts.Count == 1)
            return dicts[0];

        return new CompositeDictionary(dicts, name);
    }

    /// <summary>
    /// Get a cached dictionary by path, or null if not cached.
    /// </summary>
    public IWordDictionary? GetCached(string path, DictionaryLoadOptions? options = null)
    {
        var cacheKey = GetCacheKey(path, options);
        return _cache.TryGetValue(cacheKey, out var dict) ? dict : null;
    }

    /// <summary>
    /// Clear the dictionary cache.
    /// </summary>
    public void ClearCache()
    {
        _cache.Clear();
    }

    /// <summary>
    /// Find a provider that can load the given path.
    /// </summary>
    public IWordDictionaryProvider? FindProvider(string path)
    {
        lock (_providerLock)
        {
            return _providers.FirstOrDefault(p => p.CanLoad(path));
        }
    }

    private static string GetCacheKey(string path, DictionaryLoadOptions? options)
    {
        var normalizedPath = Path.GetFullPath(path);
        if (options == null)
            return normalizedPath;
        
        // Include relevant options in cache key
        return $"{normalizedPath}|{options.NormalizeToLower}|{options.IgnoreDiacritics}|{options.MinWordLength}|{options.MaxWordLength}";
    }
}
