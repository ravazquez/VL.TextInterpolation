using System.Collections.Concurrent;

namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// A high-performance dictionary wrapper that adds indexing, caching, and pathfinding.
/// Wrap any IWordDictionary to get performance features.
/// 
/// <example>
/// var fast = new PerformantDictionary(myDict);
/// await fast.BuildIndexAsync();
/// fast.WarmUp(commonWords);
/// var path = fast.FindPath("cat", "dog");
/// </example>
/// </summary>
public class PerformantDictionary : IWordDictionary, IIndexedDictionary, ICachingDictionary, IPathfindingDictionary
{
    private readonly IWordDictionary _inner;
    
    // Indexes
    private Dictionary<int, List<string>>? _lengthIndex;
    private Dictionary<string, HashSet<string>>? _bigramIndex;
    private bool _isIndexed;
    
    // Caches
    private ConcurrentDictionary<string, List<(string word, float distance)>>? _neighborCache;
    private ConcurrentDictionary<string, IReadOnlyList<string>?>? _pathCache;
    private int _maxCacheSize;
    
    // Configuration
    private readonly PerformantDictionaryConfig _config;

    public PerformantDictionary(IWordDictionary inner, PerformantDictionaryConfig? config = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _config = config ?? PerformantDictionaryConfig.Default;
        _maxCacheSize = _config.MaxCacheSize;
        
        if (_config.EnableCaching)
        {
            _neighborCache = new ConcurrentDictionary<string, List<(string, float)>>(StringComparer.OrdinalIgnoreCase);
            _pathCache = new ConcurrentDictionary<string, IReadOnlyList<string>?>(StringComparer.OrdinalIgnoreCase);
        }
        
        if (_config.AutoIndex)
        {
            BuildIndex(_config.IndexingOptions);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // IWordDictionary Implementation (delegates to inner)
    // ═══════════════════════════════════════════════════════════════════════════

    public string Name => $"{_inner.Name} (Performant)";
    public string? Language => _inner.Language;
    public string? Region => _inner.Region;
    public int Count => _inner.Count;
    public IEnumerable<string> Words => _inner.Words;

    public bool Contains(string word) => _inner.Contains(word);

    public IEnumerable<string> GetByPrefix(string prefix, int maxResults = 100)
        => _inner.GetByPrefix(prefix, maxResults);

    public IEnumerable<string> GetByLength(int length)
    {
        if (_lengthIndex != null && _lengthIndex.TryGetValue(length, out var words))
            return words;
        return _inner.GetByLength(length);
    }

    public IEnumerable<string> GetNeighbors(string word, int maxEditDistance = 1)
    {
        // Check cache first
        var cacheKey = $"{word}:{maxEditDistance}";
        if (_neighborCache != null && _neighborCache.TryGetValue(cacheKey, out var cached))
        {
            return cached.Select(n => n.word);
        }

        // Use index if available
        IEnumerable<string> neighbors;
        if (_isIndexed && _lengthIndex != null)
        {
            neighbors = GetNeighborsIndexed(word, maxEditDistance);
        }
        else
        {
            neighbors = _inner.GetNeighbors(word, maxEditDistance);
        }

        // Cache results
        var result = neighbors.Select(n => (n, (float)EditDistance(word, n))).ToList();
        TryCache(_neighborCache, cacheKey, result);
        
        return result.Select(n => n.Item1);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // IIndexedDictionary Implementation
    // ═══════════════════════════════════════════════════════════════════════════

    public bool IsIndexed => _isIndexed;

    public void BuildIndex(IndexingOptions? options = null)
    {
        options ??= IndexingOptions.Default;
        var words = _inner.Words.ToList();
        int total = words.Count;
        int processed = 0;

        // Length index
        if (options.BuildLengthIndex)
        {
            _lengthIndex = new Dictionary<int, List<string>>();
            foreach (var word in words)
            {
                if (!_lengthIndex.TryGetValue(word.Length, out var list))
                {
                    list = new List<string>();
                    _lengthIndex[word.Length] = list;
                }
                list.Add(word);
                
                processed++;
                if (processed % 10000 == 0)
                    options.OnProgress?.Invoke((float)processed / total * 0.5f);
            }
        }

        // Bigram index
        if (options.BuildBigramIndex)
        {
            _bigramIndex = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            processed = 0;
            
            foreach (var word in words)
            {
                var normalized = word.ToLowerInvariant();
                
                for (int len = options.MinBigramLength; len <= options.MaxBigramLength; len++)
                {
                    for (int i = 0; i <= normalized.Length - len; i++)
                    {
                        var ngram = normalized.Substring(i, len);
                        if (!_bigramIndex.TryGetValue(ngram, out var set))
                        {
                            set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            _bigramIndex[ngram] = set;
                        }
                        set.Add(word);
                    }
                }
                
                processed++;
                if (processed % 10000 == 0)
                    options.OnProgress?.Invoke(0.5f + (float)processed / total * 0.5f);
            }
        }

        _isIndexed = true;
        options.OnProgress?.Invoke(1.0f);
    }

    public async Task BuildIndexAsync(IndexingOptions? options = null, CancellationToken cancellationToken = default)
    {
        await Task.Run(() => BuildIndex(options), cancellationToken);
    }

    public void ClearIndex()
    {
        _lengthIndex = null;
        _bigramIndex = null;
        _isIndexed = false;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // ICachingDictionary Implementation
    // ═══════════════════════════════════════════════════════════════════════════

    public bool CachingEnabled
    {
        get => _neighborCache != null;
        set
        {
            if (value && _neighborCache == null)
            {
                _neighborCache = new ConcurrentDictionary<string, List<(string, float)>>(StringComparer.OrdinalIgnoreCase);
                _pathCache = new ConcurrentDictionary<string, IReadOnlyList<string>?>(StringComparer.OrdinalIgnoreCase);
            }
            else if (!value)
            {
                _neighborCache = null;
                _pathCache = null;
            }
        }
    }

    public int CacheCount => (_neighborCache?.Count ?? 0) + (_pathCache?.Count ?? 0);

    public void ClearCache()
    {
        _neighborCache?.Clear();
        _pathCache?.Clear();
    }

    public void WarmUp(IEnumerable<string> words)
    {
        if (!_isIndexed) BuildIndex();
        
        foreach (var word in words)
        {
            if (!_inner.Contains(word)) continue;
            
            // Pre-compute neighbors
            _ = GetNeighbors(word, _config.DefaultMaxEditDistance).ToList();
        }
    }

    public async Task WarmUpAsync(IEnumerable<string> words, CancellationToken cancellationToken = default)
    {
        if (!_isIndexed) await BuildIndexAsync(cancellationToken: cancellationToken);
        
        var wordList = words.ToList();
        await Task.Run(() =>
        {
            foreach (var word in wordList)
            {
                if (cancellationToken.IsCancellationRequested) break;
                if (!_inner.Contains(word)) continue;
                _ = GetNeighbors(word, _config.DefaultMaxEditDistance).ToList();
            }
        }, cancellationToken);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // IPathfindingDictionary Implementation
    // ═══════════════════════════════════════════════════════════════════════════

    public IReadOnlyList<string>? FindPath(string from, string to, PathfindingOptions? options = null)
    {
        options ??= PathfindingOptions.Default;
        
        // Check cache
        var cacheKey = $"{from.ToLowerInvariant()}:{to.ToLowerInvariant()}";
        if (_pathCache != null && _pathCache.TryGetValue(cacheKey, out var cached))
        {
            return ResamplePath(cached, options.TargetSteps);
        }

        // Ensure indexed
        if (!_isIndexed) BuildIndex();

        // Find path using BFS or bidirectional search
        var path = options.BidirectionalSearch
            ? FindPathBidirectional(from, to, options)
            : FindPathBfs(from, to, options);

        // Cache result
        TryCache(_pathCache, cacheKey, path);

        return ResamplePath(path, options.TargetSteps);
    }

    public async Task<IReadOnlyList<string>?> FindPathAsync(
        string from, 
        string to, 
        PathfindingOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return await Task.Run(() => FindPath(from, to, options), cancellationToken);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Private Helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private IEnumerable<string> GetNeighborsIndexed(string word, int maxEditDistance)
    {
        if (_lengthIndex == null) yield break;
        
        var minLen = Math.Max(1, word.Length - maxEditDistance);
        var maxLen = word.Length + maxEditDistance;

        // Use bigram index if available for pre-filtering
        HashSet<string>? candidates = null;
        if (_bigramIndex != null && maxEditDistance <= 2)
        {
            candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var normalized = word.ToLowerInvariant();
            
            // Collect candidates from all n-grams (1-char, 2-char, 3-char, etc)
            // Using unigrams (1-char) ensures we find words with edit distance 1
            for (int len = 1; len <= Math.Min(3, normalized.Length); len++)
            {
                for (int i = 0; i <= normalized.Length - len; i++)
                {
                    var ngram = normalized.Substring(i, len);
                    if (_bigramIndex.TryGetValue(ngram, out var matches))
                    {
                        foreach (var match in matches)
                        {
                            if (match.Length >= minLen && match.Length <= maxLen)
                                candidates.Add(match);
                        }
                    }
                }
            }
        }

        // Check candidates or all words of appropriate length
        for (int len = minLen; len <= maxLen; len++)
        {
            if (!_lengthIndex.TryGetValue(len, out var wordsOfLength))
                continue;

            foreach (var candidate in wordsOfLength)
            {
                if (candidate.Equals(word, StringComparison.OrdinalIgnoreCase))
                    continue;

                // If we have bigram candidates, only check those
                if (candidates != null && !candidates.Contains(candidate))
                    continue;

                if (EditDistance(word, candidate, maxEditDistance) <= maxEditDistance)
                {
                    yield return candidate;
                }
            }
        }
    }

    private IReadOnlyList<string>? FindPathBfs(string from, string to, PathfindingOptions options)
    {
        if (!_inner.Contains(from) || !_inner.Contains(to))
            return null;

        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return new List<string> { from };

        var queue = new Queue<List<string>>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
        queue.Enqueue(new List<string> { from });

        while (queue.Count > 0)
        {
            var path = queue.Dequeue();
            if (path.Count > options.MaxSteps) continue;

            var current = path[^1];
            var neighbors = GetNeighborsWithDistance(current, options.MaxEditDistance)
                .Take(options.MaxNeighbors);

            foreach (var (neighbor, _) in neighbors)
            {
                if (visited.Contains(neighbor)) continue;
                visited.Add(neighbor);

                var newPath = new List<string>(path) { neighbor };

                if (neighbor.Equals(to, StringComparison.OrdinalIgnoreCase))
                    return newPath;

                queue.Enqueue(newPath);
            }
        }

        return null;
    }

    private IReadOnlyList<string>? FindPathBidirectional(string from, string to, PathfindingOptions options)
    {
        if (!_inner.Contains(from) || !_inner.Contains(to))
            return null;

        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return new List<string> { from };

        var forwardVisited = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            { [from] = new List<string> { from } };
        var backwardVisited = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            { [to] = new List<string> { to } };

        var forwardFrontier = new List<string> { from };
        var backwardFrontier = new List<string> { to };

        for (int step = 0; step < options.MaxSteps / 2; step++)
        {
            // Expand forward
            var newForward = new List<string>();
            foreach (var word in forwardFrontier.Take(options.BeamWidth))
            {
                foreach (var (neighbor, _) in GetNeighborsWithDistance(word, options.MaxEditDistance).Take(options.MaxNeighbors))
                {
                    if (forwardVisited.ContainsKey(neighbor)) continue;
                    
                    var path = new List<string>(forwardVisited[word]) { neighbor };
                    forwardVisited[neighbor] = path;
                    newForward.Add(neighbor);

                    // Check for meeting point
                    if (backwardVisited.TryGetValue(neighbor, out var backPath))
                    {
                        var result = new List<string>(path);
                        for (int i = backPath.Count - 2; i >= 0; i--)
                            result.Add(backPath[i]);
                        return result;
                    }
                }
            }
            forwardFrontier = newForward;

            // Expand backward
            var newBackward = new List<string>();
            foreach (var word in backwardFrontier.Take(options.BeamWidth))
            {
                foreach (var (neighbor, _) in GetNeighborsWithDistance(word, options.MaxEditDistance).Take(options.MaxNeighbors))
                {
                    if (backwardVisited.ContainsKey(neighbor)) continue;
                    
                    var path = new List<string>(backwardVisited[word]) { neighbor };
                    backwardVisited[neighbor] = path;
                    newBackward.Add(neighbor);

                    // Check for meeting point
                    if (forwardVisited.TryGetValue(neighbor, out var forwardPath))
                    {
                        var result = new List<string>(forwardPath);
                        for (int i = path.Count - 2; i >= 0; i--)
                            result.Add(path[i]);
                        return result;
                    }
                }
            }
            backwardFrontier = newBackward;

            if (forwardFrontier.Count == 0 && backwardFrontier.Count == 0)
                break;
        }

        return null;
    }

    private IEnumerable<(string word, float distance)> GetNeighborsWithDistance(string word, int maxEditDistance)
    {
        var cacheKey = $"{word}:{maxEditDistance}";
        if (_neighborCache != null && _neighborCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var neighbors = GetNeighborsIndexed(word, maxEditDistance)
            .Select(n => (n, (float)EditDistance(word, n)))
            .OrderBy(n => n.Item2)
            .ToList();

        TryCache(_neighborCache, cacheKey, neighbors);
        return neighbors;
    }

    private static IReadOnlyList<string>? ResamplePath(IReadOnlyList<string>? path, int targetSteps)
    {
        if (path == null || targetSteps <= 0 || path.Count <= targetSteps)
            return path;

        var result = new List<string> { path[0] };
        var step = (float)(path.Count - 1) / (targetSteps - 1);
        
        for (int i = 1; i < targetSteps - 1; i++)
        {
            var index = (int)(i * step);
            result.Add(path[index]);
        }
        
        result.Add(path[^1]);
        return result;
    }

    private void TryCache<T>(ConcurrentDictionary<string, T>? cache, string key, T value)
    {
        if (cache == null) return;
        
        // Simple size limit - clear half when full
        if (cache.Count >= _maxCacheSize)
        {
            var toRemove = cache.Keys.Take(_maxCacheSize / 2).ToList();
            foreach (var k in toRemove)
                cache.TryRemove(k, out _);
        }
        
        cache[key] = value;
    }

    private static int EditDistance(string a, string b, int maxDistance = int.MaxValue)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;
        if (Math.Abs(a.Length - b.Length) > maxDistance) return maxDistance + 1;

        var prevRow = new int[b.Length + 1];
        var currRow = new int[b.Length + 1];

        for (int j = 0; j <= b.Length; j++)
            prevRow[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            currRow[0] = i;
            int minInRow = i;

            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                currRow[j] = Math.Min(
                    Math.Min(currRow[j - 1] + 1, prevRow[j] + 1),
                    prevRow[j - 1] + cost);
                
                minInRow = Math.Min(minInRow, currRow[j]);
            }

            if (minInRow > maxDistance)
                return maxDistance + 1;

            (prevRow, currRow) = (currRow, prevRow);
        }

        return prevRow[b.Length];
    }
}

/// <summary>
/// Configuration for PerformantDictionary.
/// </summary>
public record PerformantDictionaryConfig
{
    /// <summary>
    /// Default configuration.
    /// </summary>
    public static PerformantDictionaryConfig Default { get; } = new();

    /// <summary>
    /// Fast configuration - less memory, quicker startup.
    /// </summary>
    public static PerformantDictionaryConfig Fast { get; } = new()
    {
        AutoIndex = false,
        EnableCaching = true,
        MaxCacheSize = 1000,
        IndexingOptions = IndexingOptions.Minimal
    };

    /// <summary>
    /// Quality configuration - more memory, better performance.
    /// </summary>
    public static PerformantDictionaryConfig Quality { get; } = new()
    {
        AutoIndex = true,
        EnableCaching = true,
        MaxCacheSize = 50000,
        IndexingOptions = IndexingOptions.Full
    };

    /// <summary>
    /// Whether to automatically build indexes on construction.
    /// </summary>
    public bool AutoIndex { get; init; } = true;

    /// <summary>
    /// Whether to enable caching.
    /// </summary>
    public bool EnableCaching { get; init; } = true;

    /// <summary>
    /// Maximum cache size.
    /// </summary>
    public int MaxCacheSize { get; init; } = 10000;

    /// <summary>
    /// Default max edit distance for neighbor searches.
    /// </summary>
    public int DefaultMaxEditDistance { get; init; } = 1;

    /// <summary>
    /// Indexing options to use when AutoIndex is true.
    /// </summary>
    public IndexingOptions IndexingOptions { get; init; } = IndexingOptions.Default;
}
