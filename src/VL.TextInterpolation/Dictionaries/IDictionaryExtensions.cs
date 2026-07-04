namespace VL.TextInterpolation.Dictionaries;

/// <summary>
/// Interface for dictionaries that support indexing for fast neighbor lookups.
/// Implement this to enable efficient pathfinding through your dictionary.
/// </summary>
public interface IIndexedDictionary : IWordDictionary
{
    /// <summary>
    /// Whether the dictionary has been indexed for fast lookups.
    /// </summary>
    bool IsIndexed { get; }

    /// <summary>
    /// Build indexes for fast neighbor/prefix/length lookups.
    /// Call this after loading if you need fast GetNeighbors performance.
    /// </summary>
    void BuildIndex(IndexingOptions? options = null);

    /// <summary>
    /// Build indexes asynchronously.
    /// </summary>
    Task BuildIndexAsync(IndexingOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clear indexes to free memory.
    /// </summary>
    void ClearIndex();
}

/// <summary>
/// Interface for dictionaries that support caching.
/// </summary>
public interface ICachingDictionary : IWordDictionary
{
    /// <summary>
    /// Whether caching is enabled.
    /// </summary>
    bool CachingEnabled { get; set; }

    /// <summary>
    /// Number of cached entries.
    /// </summary>
    int CacheCount { get; }

    /// <summary>
    /// Clear the cache.
    /// </summary>
    void ClearCache();

    /// <summary>
    /// Pre-populate the cache with common lookups.
    /// </summary>
    void WarmUp(IEnumerable<string> words);

    /// <summary>
    /// Pre-populate the cache asynchronously.
    /// </summary>
    Task WarmUpAsync(IEnumerable<string> words, CancellationToken cancellationToken = default);
}

/// <summary>
/// Options for building dictionary indexes.
/// </summary>
public record IndexingOptions
{
    /// <summary>
    /// Whether to build a bigram index for fast neighbor lookups.
    /// Increases memory but dramatically speeds up GetNeighbors.
    /// </summary>
    public bool BuildBigramIndex { get; init; } = true;

    /// <summary>
    /// Whether to build a length index for fast length-based lookups.
    /// Small memory cost, speeds up GetByLength and neighbor search.
    /// </summary>
    public bool BuildLengthIndex { get; init; } = true;

    /// <summary>
    /// Minimum bigram length to index (1 = unigrams, 2 = bigrams only).
    /// </summary>
    public int MinBigramLength { get; init; } = 1;

    /// <summary>
    /// Maximum bigram length to index.
    /// </summary>
    public int MaxBigramLength { get; init; } = 3;

    /// <summary>
    /// Progress callback (0.0 to 1.0).
    /// </summary>
    public Action<float>? OnProgress { get; init; }

    public static IndexingOptions Default { get; } = new();
    public static IndexingOptions Minimal { get; } = new() { BuildBigramIndex = false };
    public static IndexingOptions Full { get; } = new() { MaxBigramLength = 4 };
}
