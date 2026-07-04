namespace VL.TextInterpolation.Dictionaries;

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

    public IEnumerable<string> GetByLength(int length)
        => _inner.Value.GetByLength(length);
}
