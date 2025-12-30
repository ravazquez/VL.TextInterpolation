using VL.TextInterpolation.Phonetics;

namespace VL.TextInterpolation.Orthographic;

/// <summary>
/// Provides global access to the orthographic graph for pathfinding between any words.
/// Uses the same IPA database as PhoneticGraph (for its word list) but finds paths
/// based on spelling similarity instead of sound similarity.
/// </summary>
public static class OrthographicGraphProvider
{
    private static OrthographicGraph? _graph;
    private static readonly object _lock = new();
    private static bool _initialized;
    private static bool _isLoading;
    private static string _status = "Not initialized";
    
    /// <summary>
    /// Whether the graph is currently loading.
    /// </summary>
    public static bool IsLoading => _isLoading;
    
    /// <summary>
    /// Whether the graph is ready to use.
    /// </summary>
    public static bool IsReady => _initialized && !_isLoading;
    
    /// <summary>
    /// Status message describing the current state.
    /// </summary>
    public static string Status => _status;
    
    /// <summary>
    /// Gets the global orthographic graph instance.
    /// Lazily initializes from the PhoneticGraphProvider's word list.
    /// </summary>
    public static OrthographicGraph Graph
    {
        get
        {
            EnsureInitialized();
            return _graph!;
        }
    }
    
    /// <summary>
    /// Whether the graph has been initialized.
    /// </summary>
    public static bool IsInitialized => _initialized;
    
    /// <summary>
    /// Number of words in the graph.
    /// </summary>
    public static int WordCount => _initialized ? _graph!.WordCount : 0;
    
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
        _status = "Waiting for PhoneticGraph...";
        
        try
        {
            // Trigger PhoneticGraph initialization if not ready
            if (!PhoneticGraphProvider.IsReady)
            {
                _ = PhoneticGraphProvider.Graph; // This triggers initialization
            }
            
            // Wait a moment for it to load (in case it's async)
            int retries = 50;
            while (!PhoneticGraphProvider.IsReady && retries-- > 0)
            {
                Thread.Sleep(100);
            }
            
            if (!PhoneticGraphProvider.IsReady || PhoneticGraphProvider.WordCount == 0)
            {
                _status = "PhoneticGraph not available or empty";
                _graph = new OrthographicGraph(Array.Empty<string>());
                _initialized = true;
                return;
            }
            
            _status = "Building orthographic index...";
            
            // Get word list from PhoneticGraph
            var words = PhoneticGraphProvider.Graph.GetAllWords();
            
            _graph = new OrthographicGraph(words);
            _initialized = true;
            _status = $"Ready: {_graph.WordCount:N0} words indexed";
        }
        catch (Exception ex)
        {
            _status = $"Error: {ex.Message}";
            _graph = new OrthographicGraph(Array.Empty<string>());
            _initialized = true;
        }
        finally
        {
            _isLoading = false;
        }
    }
    
    /// <summary>
    /// Forces reinitialization.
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
    /// Warms up the cache by pre-computing paths for common word pairs.
    /// Call this after initialization to avoid first-query latency.
    /// </summary>
    public static void WarmUp()
    {
        if (!IsReady) return;
        
        // Pre-compute some common paths to warm the neighbor cache
        var warmupPairs = new[]
        {
            ("noche", "night"),
            ("amor", "love"),
            ("vida", "life"),
            ("corazón", "heart"),
            ("tiempo", "time"),
            ("mundo", "world")
        };
        
        foreach (var (from, to) in warmupPairs)
        {
            try
            {
                Graph.FindPath(from, to, maxSteps: 8);
            }
            catch
            {
                // Ignore errors during warmup
            }
        }
    }
    
    /// <summary>
    /// Finds an orthographic path between two words.
    /// </summary>
    public static List<string>? FindPath(string from, string to, int maxSteps = 15)
    {
        return Graph.FindPath(from, to, maxSteps);
    }
}
