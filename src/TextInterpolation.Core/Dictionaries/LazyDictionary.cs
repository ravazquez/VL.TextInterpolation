namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// A lazily-loaded dictionary that only loads words when first accessed.
/// Useful for large dictionaries that may not always be needed.
/// </summary>
public sealed class LazyDictionary : IWordDictionary
{
    private readonly Func<IWordDictionary> _factory;
    private readonly Lazy<IWordDictionary> _inner;

    public LazyDictionary(Func<IWordDictionary> factory, string name = "Lazy Dictionary")
    {
        _factory = factory;
        _inner = new Lazy<IWordDictionary>(factory);
        Name = name;
    }

    public LazyDictionary(string path, string? name = null)
        : this(() => DictionaryRegistry.Default.Load(path), name ?? Path.GetFileName(path))
    {
    }

    public string Name { get; }
    
    public string? Language => _inner.Value.Language;
    public string? Region => _inner.Value.Region;
    public int Count => _inner.Value.Count;
    public IEnumerable<string> Words => _inner.Value.Words;

    /// <summary>
    /// Whether the dictionary has been loaded yet.
    /// </summary>
    public bool IsLoaded => _inner.IsValueCreated;

    public bool Contains(string word) => _inner.Value.Contains(word);
    
    public IEnumerable<string> GetNeighbors(string word, int maxEditDistance = 1) 
        => _inner.Value.GetNeighbors(word, maxEditDistance);
    
    public IEnumerable<string> GetByPrefix(string prefix, int maxResults = 100) 
        => _inner.Value.GetByPrefix(prefix, maxResults);
    
    public IEnumerable<string> GetByLength(int length) 
        => _inner.Value.GetByLength(length);
}

/// <summary>
/// A dictionary wrapper that normalizes all lookups (case, diacritics).
/// </summary>
public sealed class NormalizedDictionary : IWordDictionary
{
    private readonly IWordDictionary _inner;
    private readonly Func<string, string> _normalizer;

    public NormalizedDictionary(
        IWordDictionary inner, 
        bool lowercaseNormalization = true,
        bool removeDiacritics = false)
    {
        _inner = inner;
        
        _normalizer = (lowercaseNormalization, removeDiacritics) switch
        {
            (true, true) => s => RemoveDiacritics(s.ToLowerInvariant()),
            (true, false) => s => s.ToLowerInvariant(),
            (false, true) => RemoveDiacritics,
            _ => s => s
        };

        Name = $"{inner.Name} (normalized)";
    }

    public string Name { get; }
    public string? Language => _inner.Language;
    public string? Region => _inner.Region;
    public int Count => _inner.Count;
    public IEnumerable<string> Words => _inner.Words;

    public bool Contains(string word) => _inner.Contains(_normalizer(word));
    
    public IEnumerable<string> GetNeighbors(string word, int maxEditDistance = 1) 
        => _inner.GetNeighbors(_normalizer(word), maxEditDistance);
    
    public IEnumerable<string> GetByPrefix(string prefix, int maxResults = 100) 
        => _inner.GetByPrefix(_normalizer(prefix), maxResults);
    
    public IEnumerable<string> GetByLength(int length) 
        => _inner.GetByLength(length);

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
        var chars = normalized.Where(c => 
            System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != 
            System.Globalization.UnicodeCategory.NonSpacingMark);
        return new string(chars.ToArray()).Normalize(System.Text.NormalizationForm.FormC);
    }
}
