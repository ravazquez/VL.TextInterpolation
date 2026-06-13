namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Provides global access to the phonetic graph for pathfinding between any words.
/// Lazily initializes the graph from IPA data files.
/// </summary>
public static class PhoneticGraphProvider
{
    private static PhoneticGraph? _graph;
    private static readonly object _lock = new();
    private static bool _initialized;
    private static bool _isLoading;
    private static string? _customDataPath;
    private static string _status = "Not initialized";
    
    /// <summary>
    /// Sets a custom path to the IPA data directory (containing .txt files).
    /// Must be called BEFORE first access to Graph/WordCount/FindPath.
    /// </summary>
    /// <param name="path">Absolute path to directory containing IPA .txt files (e.g., "C:/Data/ipa-dict")</param>
    public static void SetDataPath(string path)
    {
        if (_initialized)
        {
            throw new InvalidOperationException(
                "Cannot set data path after graph is initialized. Use SetDataPathAndReinitialize instead.");
        }
        _customDataPath = path;
    }
    
    /// <summary>
    /// Sets the data path and forces reinitialization if already initialized.
    /// </summary>
    /// <param name="path">Absolute path to directory containing IPA .txt files</param>
    public static void SetDataPathAndReinitialize(string path)
    {
        lock (_lock)
        {
            _customDataPath = path;
            _initialized = false;
            _graph = null;
            CurrentDataPath = null;
            _status = "Pending reload...";
        }
        // Trigger initialization outside lock
        EnsureInitialized();
    }
    
    /// <summary>
    /// Gets the current data path (custom or auto-detected).
    /// </summary>
    public static string? CurrentDataPath { get; private set; }
    
    /// <summary>
    /// Whether the graph is currently loading data.
    /// </summary>
    public static bool IsLoading => _isLoading;
    
    /// <summary>
    /// Whether the graph is ready to use (initialized and not loading).
    /// </summary>
    public static bool IsReady => _initialized && !_isLoading;
    
    /// <summary>
    /// Status message describing the current state.
    /// </summary>
    public static string Status => _status;
    
    /// <summary>
    /// Gets the global phonetic graph instance.
    /// Lazily loads IPA data on first access.
    /// Returns null if initialization is in progress or failed.
    /// </summary>
    public static PhoneticGraph? Graph
    {
        get
        {
            EnsureInitialized();
            return _graph;
        }
    }
    
    /// <summary>
    /// Gets the global phonetic graph instance, throwing if not available.
    /// Use this when you need a non-null graph and want an explicit exception.
    /// </summary>
    public static PhoneticGraph GraphRequired => Graph ?? throw new InvalidOperationException(
        $"Phonetic graph not available. Status: {Status}");

    /// <summary>
    /// Whether the graph has been initialized.
    /// </summary>
    public static bool IsInitialized => _initialized;
    
    /// <summary>
    /// Whether a valid graph is available for use.
    /// Checks that initialization is complete AND the graph was successfully created.
    /// </summary>
    public static bool HasGraph => _graph != null && _initialized && !_isLoading;
    
    /// <summary>
    /// Number of words in the graph (returns 0 if not ready).
    /// </summary>
    public static int WordCount => _graph?.WordCount ?? 0;
    
    private static void EnsureInitialized()
    {
        if (!_initialized && !_isLoading)
        {
            lock (_lock)
            {
                if (!_initialized && !_isLoading)
                {
                    Initialize();
                }
            }
        }
    }
    
    private static void Initialize()
    {
        _isLoading = true;
        _status = "Loading IPA data...";
        
        try
        {
            var wordToIpa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            
            // If custom path is set, use it directly
            if (!string.IsNullOrEmpty(_customDataPath))
            {
                if (Directory.Exists(_customDataPath))
                {
                    CurrentDataPath = _customDataPath;
                    _status = $"Loading from {_customDataPath}...";
                    LoadFromDirectory(_customDataPath, wordToIpa);
                }
                else
                {
                    _status = $"Data path not found: {_customDataPath}";
                }
            }
            else
            {
                // Auto-detect: Load from bundled IPA data
                _status = "Auto-detecting IPA data path...";
                var assemblyDir = Path.GetDirectoryName(typeof(PhoneticGraphProvider).Assembly.Location);
                
                // Try multiple possible paths
                var possiblePaths = new List<string>();
                
                if (assemblyDir != null)
                {
                    possiblePaths.AddRange(new[]
                    {
                        Path.Combine(assemblyDir, "Data", "ipa-dict"),
                        Path.Combine(assemblyDir, "..", "Data", "ipa-dict"),
                    });
                    
                    // Walk up looking for Data/ipa-dict
                    var dir = assemblyDir;
                    for (int i = 0; i < 10 && dir != null; i++)
                    {
                        possiblePaths.Add(Path.Combine(dir, "Data", "ipa-dict"));
                        possiblePaths.Add(Path.Combine(dir, "src", "Data", "ipa-dict"));
                        dir = Path.GetDirectoryName(dir);
                    }
                }
                
                // Also check relative to current directory
                possiblePaths.Add(Path.Combine(Directory.GetCurrentDirectory(), "Data", "ipa-dict"));
                possiblePaths.Add(Path.Combine(Directory.GetCurrentDirectory(), "src", "Data", "ipa-dict"));
                possiblePaths.Add(Path.Combine(Directory.GetCurrentDirectory(), "src", "TextInterpolation.Core", "Data", "ipa-dict"));
                
                foreach (var path in possiblePaths)
                {
                    var fullPath = Path.GetFullPath(path);
                    // Require actual data files, so an empty Data/ipa-dict (e.g. in a build
                    // output) doesn't shadow the real one further up the tree.
                    if (Directory.Exists(fullPath) && Directory.EnumerateFiles(fullPath, "*.txt").Any())
                    {
                        CurrentDataPath = fullPath;
                        _status = $"Loading from {fullPath}...";
                        LoadFromDirectory(fullPath, wordToIpa);
                        break;
                    }
                }
                
                if (CurrentDataPath == null)
                {
                    _status = "No IPA data found (auto-detect failed)";
                }
            }
            
            // Create graph even if empty (will use rule-based transcription)
            _graph = new PhoneticGraph(wordToIpa);
            _initialized = true;
            
            if (wordToIpa.Count > 0)
            {
                _status = $"Ready: {wordToIpa.Count:N0} words loaded from {CurrentDataPath}";
            }
            else
            {
                _status = "Ready (no IPA data - using fallback)";
            }
        }
        catch (Exception ex)
        {
            _status = $"Error: {ex.Message}";
            // Create empty graph as fallback
            _graph = new PhoneticGraph(new Dictionary<string, string>());
            _initialized = true;
        }
        finally
        {
            _isLoading = false;
        }
    }
    
    private static void LoadFromDirectory(string path, Dictionary<string, string> wordToIpa)
    {
        foreach (var file in Directory.GetFiles(path, "*.txt"))
        {
            try
            {
                var dict = IpaDataLoader.LoadIpaDictFile(file);
                foreach (var (word, ipa) in dict)
                {
                    // Don't overwrite existing entries (first language wins)
                    wordToIpa.TryAdd(word, ipa);
                }
            }
            catch
            {
                // Skip problematic files
            }
        }
    }
    
    /// <summary>
    /// Forces reinitialization of the graph.
    /// </summary>
    public static void Reinitialize()
    {
        lock (_lock)
        {
            _initialized = false;
            _graph = null;
            Initialize();
        }
    }
    
    /// <summary>
    /// Warms up the cache by pre-computing neighbors for sample words.
    /// Call this after initialization to avoid first-query latency.
    /// Safe to call at any time - returns early if graph is not ready.
    /// </summary>
    public static void WarmUp()
    {
        var graph = _graph;
        if (graph == null || !IsReady) return;
        
        // Sample a few words to pre-populate the neighbor cache
        var sampleWords = new[] { "love", "amor", "heart", "corazón", "noche", "night", "life", "vida" };
        foreach (var word in sampleWords)
        {
            try
            {
                graph.FindNeighbors(word, 30, 0.35f);
            }
            catch
            {
                // Ignore errors during warmup
            }
        }
    }
    
    /// <summary>
    /// Finds a phonetic path between any two words.
    /// Returns null if graph is not available.
    /// </summary>
    public static List<string>? FindPath(string from, string to, int maxSteps = 20)
    {
        var graph = Graph; // property getter triggers lazy initialization
        return graph?.FindPath(from, to, maxSteps);
    }
    
    /// <summary>
    /// Finds neighbors of a word in phonetic space.
    /// Returns empty list if graph is not available.
    /// </summary>
    public static List<(string word, float distance)> FindNeighbors(string word, int maxCount = 20)
    {
        var graph = Graph; // property getter triggers lazy initialization
        return graph?.FindNeighbors(word, maxCount) ?? new List<(string, float)>();
    }
}
