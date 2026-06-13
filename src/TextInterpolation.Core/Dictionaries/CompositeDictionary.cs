namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// A dictionary that combines multiple dictionaries into one.
/// Lookups check all underlying dictionaries.
/// </summary>
public sealed class CompositeDictionary : IWordDictionary
{
    private readonly IReadOnlyList<IWordDictionary> _dictionaries;
    private readonly Lazy<HashSet<string>> _allWords;
    private readonly Lazy<Dictionary<int, List<string>>> _byLength;

    public CompositeDictionary(IEnumerable<IWordDictionary> dictionaries, string? name = null)
    {
        _dictionaries = dictionaries.ToList();
        
        if (_dictionaries.Count == 0)
            throw new ArgumentException("At least one dictionary is required", nameof(dictionaries));

        Name = name ?? $"Combined ({string.Join(" + ", _dictionaries.Select(d => d.Name))})";
        
        // Infer language if all dictionaries share the same language
        var languages = _dictionaries.Select(d => d.Language).Where(l => l != null).Distinct().ToList();
        Language = languages.Count == 1 ? languages[0] : null;
        
        // Infer region similarly
        var regions = _dictionaries.Select(d => d.Region).Where(r => r != null).Distinct().ToList();
        Region = regions.Count == 1 ? regions[0] : null;

        // Lazily compute combined word set
        _allWords = new Lazy<HashSet<string>>(() =>
        {
            var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var dict in _dictionaries)
            {
                foreach (var word in dict.Words)
                {
                    all.Add(word);
                }
            }
            return all;
        });

        _byLength = new Lazy<Dictionary<int, List<string>>>(() =>
            _allWords.Value
                .GroupBy(w => w.Length)
                .ToDictionary(g => g.Key, g => g.ToList()));
    }

    public string Name { get; }
    public string? Language { get; }
    public string? Region { get; }
    
    public int Count => _allWords.Value.Count;
    
    public IEnumerable<string> Words => _allWords.Value;

    public bool Contains(string word)
    {
        // Check individual dictionaries first (faster if word exists in first dict)
        foreach (var dict in _dictionaries)
        {
            if (dict.Contains(word))
                return true;
        }
        return false;
    }

    public IEnumerable<string> GetNeighbors(string word, int maxEditDistance = 1)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var dict in _dictionaries)
        {
            foreach (var neighbor in dict.GetNeighbors(word, maxEditDistance))
            {
                if (seen.Add(neighbor))
                    yield return neighbor;
            }
        }
    }

    public IEnumerable<string> GetByPrefix(string prefix, int maxResults = 100)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int count = 0;

        foreach (var dict in _dictionaries)
        {
            foreach (var word in dict.GetByPrefix(prefix, maxResults - count))
            {
                if (seen.Add(word))
                {
                    yield return word;
                    if (++count >= maxResults)
                        yield break;
                }
            }
        }
    }

    public IEnumerable<string> GetByLength(int length)
    {
        if (_byLength.Value.TryGetValue(length, out var words))
        {
            return words;
        }
        return Enumerable.Empty<string>();
    }

    /// <summary>
    /// Get the underlying dictionaries.
    /// </summary>
    public IReadOnlyList<IWordDictionary> Dictionaries => _dictionaries;
}
