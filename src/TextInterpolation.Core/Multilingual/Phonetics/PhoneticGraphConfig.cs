namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Instance-based configuration and status for the phonetic graph.
/// Use this in vvvv to configure and monitor the graph loading.
/// </summary>
public class PhoneticGraphConfig
{
    private string? _dataPath;
    
    /// <summary>
    /// Creates a new phonetic graph configuration.
    /// </summary>
    public PhoneticGraphConfig()
    {
    }
    
    /// <summary>
    /// Creates a new phonetic graph configuration with a data path.
    /// </summary>
    /// <param name="dataPath">Path to the IPA data directory</param>
    public PhoneticGraphConfig(string dataPath)
    {
        _dataPath = dataPath;
    }
    
    /// <summary>
    /// Path to the IPA data directory (containing .txt files).
    /// Setting this does NOT automatically reload - call Reload() after setting.
    /// </summary>
    public string? DataPath
    {
        get => _dataPath;
        set => _dataPath = value;
    }
    
    /// <summary>
    /// Whether the graph is currently loading data.
    /// </summary>
    public bool IsLoading => PhoneticGraphProvider.IsLoading;
    
    /// <summary>
    /// Whether the graph has finished loading and is ready to use.
    /// </summary>
    public bool IsReady => PhoneticGraphProvider.IsReady;
    
    /// <summary>
    /// Whether the graph has been initialized (may be empty if no data found).
    /// </summary>
    public bool IsInitialized => PhoneticGraphProvider.IsInitialized;
    
    /// <summary>
    /// Number of words loaded in the graph.
    /// Returns 0 if not initialized or still loading.
    /// </summary>
    public int WordCount => PhoneticGraphProvider.IsReady ? PhoneticGraphProvider.WordCount : 0;
    
    /// <summary>
    /// The path that was actually used to load data (may differ from DataPath if auto-detected).
    /// </summary>
    public string? LoadedFromPath => PhoneticGraphProvider.CurrentDataPath;
    
    /// <summary>
    /// Status message describing the current state.
    /// </summary>
    public string Status => PhoneticGraphProvider.Status;
    
    /// <summary>
    /// Reloads the graph with the current DataPath.
    /// If DataPath is null/empty, will attempt auto-detection.
    /// </summary>
    public void Reload()
    {
        if (!string.IsNullOrEmpty(_dataPath))
        {
            PhoneticGraphProvider.SetDataPathAndReinitialize(_dataPath);
        }
        else
        {
            PhoneticGraphProvider.Reinitialize();
        }
    }
    
    /// <summary>
    /// Warms up the cache by pre-computing neighbors for common words.
    /// Call this after IsReady becomes true to avoid first-query latency.
    /// </summary>
    public void WarmUp()
    {
        PhoneticGraphProvider.WarmUp();
    }
    
    /// <summary>
    /// Creates a configured instance and immediately starts loading.
    /// </summary>
    public static PhoneticGraphConfig CreateAndLoad(string dataPath)
    {
        var config = new PhoneticGraphConfig(dataPath);
        config.Reload();
        return config;
    }
}
