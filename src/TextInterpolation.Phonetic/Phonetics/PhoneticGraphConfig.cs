using TextInterpolation.Core.Dictionaries;

namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Instance-based configuration and status for the phonetic graph.
/// Use this in vvvv to configure and monitor the graph loading.
/// 
/// Combines data loading settings with performance tuning options.
/// </summary>
public class PhoneticGraphConfig
{
    private string? _dataPath;
    private DictionaryPerformanceConfig _performance = DictionaryPerformanceConfig.Default;
    
    /// <summary>
    /// Creates a new phonetic graph configuration with default settings.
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
    /// Creates a new configuration with data path and performance preset.
    /// </summary>
    public PhoneticGraphConfig(string dataPath, DictionaryPerformanceConfig performance)
    {
        _dataPath = dataPath;
        _performance = performance;
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // DATA LOADING
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Path to the IPA data directory (containing .txt files).
    /// Setting this does NOT automatically reload - call Reload() after setting.
    /// </summary>
    public string? DataPath
    {
        get => _dataPath;
        set => _dataPath = value;
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // PERFORMANCE CONFIGURATION
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Performance and quality settings.
    /// Use presets like DictionaryPerformanceConfig.Fast or .Quality,
    /// or fine-tune individual parameters.
    /// </summary>
    public DictionaryPerformanceConfig Performance
    {
        get => _performance;
        set => _performance = value ?? DictionaryPerformanceConfig.Default;
    }
    
    /// <summary>
    /// Convenience: Set performance to Fast preset.
    /// </summary>
    public void SetFastMode() => _performance = DictionaryPerformanceConfig.Fast;
    
    /// <summary>
    /// Convenience: Set performance to Quality preset.
    /// </summary>
    public void SetQualityMode() => _performance = DictionaryPerformanceConfig.Quality;
    
    /// <summary>
    /// Convenience: Set performance to Turbo (ultra-fast) preset.
    /// </summary>
    public void SetTurboMode() => _performance = DictionaryPerformanceConfig.Turbo;
    
    /// <summary>
    /// Convenience: Scale current performance settings.
    /// Scale above 1 = higher quality, slower; below 1 = lower quality, faster.
    /// </summary>
    public void ScalePerformance(float scale) => _performance = _performance.WithScale(scale);
    
    // ═══════════════════════════════════════════════════════════════════════════
    // STATUS
    // ═══════════════════════════════════════════════════════════════════════════
    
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
    
    // ═══════════════════════════════════════════════════════════════════════════
    // ACTIONS
    // ═══════════════════════════════════════════════════════════════════════════
    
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
    /// Uses words from Performance.WarmupWords.
    /// </summary>
    public void WarmUp()
    {
        // Early exit if not ready
        if (!PhoneticGraphProvider.IsReady) return;
        
        // Use static warmup method for safety
        PhoneticGraphProvider.WarmUp();
    }
    
    /// <summary>
    /// Clears all caches to free memory.
    /// Next queries will be slower until caches are repopulated.
    /// </summary>
    public void ClearCaches()
    {
        var graph = PhoneticGraphProvider.Graph;
        graph?.ClearCache();
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // FACTORY METHODS
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Creates a configured instance and immediately starts loading.
    /// </summary>
    public static PhoneticGraphConfig CreateAndLoad(string dataPath)
    {
        var config = new PhoneticGraphConfig(dataPath);
        config.Reload();
        return config;
    }
    
    /// <summary>
    /// Creates a fast-mode configuration for real-time use.
    /// </summary>
    public static PhoneticGraphConfig CreateFast(string? dataPath = null)
    {
        return new PhoneticGraphConfig
        {
            DataPath = dataPath,
            Performance = DictionaryPerformanceConfig.Fast
        };
    }
    
    /// <summary>
    /// Creates a quality-mode configuration for offline processing.
    /// </summary>
    public static PhoneticGraphConfig CreateQuality(string? dataPath = null)
    {
        return new PhoneticGraphConfig
        {
            DataPath = dataPath,
            Performance = DictionaryPerformanceConfig.Quality
        };
    }
}
