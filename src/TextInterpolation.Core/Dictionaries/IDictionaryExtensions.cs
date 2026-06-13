namespace TextInterpolation.Core.Dictionaries;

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
/// Interface for dictionaries that can compute paths between words.
/// </summary>
public interface IPathfindingDictionary : IWordDictionary
{
    /// <summary>
    /// Find a path of valid words from source to target.
    /// </summary>
    /// <param name="from">Source word</param>
    /// <param name="to">Target word</param>
    /// <param name="options">Pathfinding options (null = use defaults)</param>
    /// <returns>List of words forming a path, or null if no path found</returns>
    IReadOnlyList<string>? FindPath(string from, string to, PathfindingOptions? options = null);

    /// <summary>
    /// Find a path asynchronously.
    /// </summary>
    Task<IReadOnlyList<string>?> FindPathAsync(
        string from, 
        string to, 
        PathfindingOptions? options = null,
        CancellationToken cancellationToken = default);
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
    /// Whether to build a prefix trie for fast prefix lookups.
    /// Increases memory but speeds up GetByPrefix.
    /// </summary>
    public bool BuildPrefixIndex { get; init; } = true;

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
    public static IndexingOptions Minimal { get; } = new() { BuildBigramIndex = false, BuildPrefixIndex = false };
    public static IndexingOptions Full { get; } = new() { MaxBigramLength = 4 };
}

/// <summary>
/// Options for pathfinding through a dictionary.
/// </summary>
public record PathfindingOptions
{
    /// <summary>
    /// Maximum steps in the path.
    /// </summary>
    public int MaxSteps { get; init; } = 20;

    /// <summary>
    /// Beam width for beam search algorithms.
    /// Higher = better paths but slower.
    /// </summary>
    public int BeamWidth { get; init; } = 15;

    /// <summary>
    /// Maximum edit distance for neighbors.
    /// </summary>
    public int MaxEditDistance { get; init; } = 1;

    /// <summary>
    /// Maximum neighbors to consider at each step.
    /// </summary>
    public int MaxNeighbors { get; init; } = 50;

    /// <summary>
    /// Whether to use bidirectional search (faster for long paths).
    /// </summary>
    public bool BidirectionalSearch { get; init; } = true;

    /// <summary>
    /// Custom distance function (null = use edit distance).
    /// </summary>
    public Func<string, string, float>? DistanceFunction { get; init; }

    /// <summary>
    /// Target number of steps in the result (0 = don't resample).
    /// </summary>
    public int TargetSteps { get; init; } = 0;

    /// <summary>
    /// Progress callback (0.0 to 1.0).
    /// </summary>
    public Action<float>? OnProgress { get; init; }

    public static PathfindingOptions Default { get; } = new();
    public static PathfindingOptions Fast { get; } = new() { MaxSteps = 10, BeamWidth = 8, MaxNeighbors = 30 };
    public static PathfindingOptions Quality { get; } = new() { MaxSteps = 30, BeamWidth = 25, MaxNeighbors = 100 };
}
