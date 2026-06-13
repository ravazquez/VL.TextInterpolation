namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Performance and quality configuration for dictionary-based operations.
/// Allows trading off between speed and quality/resolution.
/// 
/// Use presets for common scenarios, or fine-tune individual parameters.
/// All parameters have sensible defaults with built-in failsafes.
/// </summary>
public record DictionaryPerformanceConfig
{
    // ═══════════════════════════════════════════════════════════════════════════
    // PRESETS
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Default balanced configuration. Good for most use cases.
    /// </summary>
    public static DictionaryPerformanceConfig Default { get; } = new();

    /// <summary>
    /// High performance mode - sacrifices quality for speed.
    /// Best for: Real-time applications, live performances, quick previews.
    /// </summary>
    public static DictionaryPerformanceConfig Fast { get; } = new()
    {
        MaxNeighborCandidates = 500,
        MaxCandidatesPerBigram = 1000,
        BeamWidth = 8,
        MaxPathSteps = 8,
        VectorPreFilterMultiplier = 2.0f,
        MaxNeighborDistance = 0.3f,
        EnableCaching = true,
        CacheSize = 5000,
    };

    /// <summary>
    /// Ultra-fast mode - minimal quality, maximum speed.
    /// Best for: Prototyping, stress testing, very low-end hardware.
    /// </summary>
    public static DictionaryPerformanceConfig Turbo { get; } = new()
    {
        MaxNeighborCandidates = 200,
        MaxCandidatesPerBigram = 500,
        BeamWidth = 4,
        MaxPathSteps = 6,
        VectorPreFilterMultiplier = 1.5f,
        MaxNeighborDistance = 0.25f,
        EnableCaching = true,
        CacheSize = 2000,
        EnableDensification = false,
    };

    /// <summary>
    /// High quality mode - sacrifices speed for better results.
    /// Best for: Offline processing, export/render, quality-critical applications.
    /// </summary>
    public static DictionaryPerformanceConfig Quality { get; } = new()
    {
        MaxNeighborCandidates = 3000,
        MaxCandidatesPerBigram = 5000,
        BeamWidth = 25,
        MaxPathSteps = 20,
        VectorPreFilterMultiplier = 4.0f,
        MaxNeighborDistance = 0.5f,
        EnableCaching = true,
        CacheSize = 20000,
        EnableDensification = true,
        DensificationThreshold = 0.25f,
        MaxDensificationInsertions = 3,
    };

    /// <summary>
    /// Maximum quality mode - no compromises.
    /// Best for: Final renders, research, finding the absolute best paths.
    /// Warning: Can be slow for large dictionaries!
    /// </summary>
    public static DictionaryPerformanceConfig Ultra { get; } = new()
    {
        MaxNeighborCandidates = 10000,
        MaxCandidatesPerBigram = 10000,
        BeamWidth = 50,
        MaxPathSteps = 30,
        VectorPreFilterMultiplier = 5.0f,
        MaxNeighborDistance = 0.6f,
        EnableCaching = true,
        CacheSize = 50000,
        EnableDensification = true,
        DensificationThreshold = 0.2f,
        MaxDensificationInsertions = 5,
    };

    // ═══════════════════════════════════════════════════════════════════════════
    // NEIGHBOR SEARCH PARAMETERS
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Maximum total candidates to consider when searching for neighbors.
    /// Higher = better quality, slower. Range: 100-10000. Default: 1500.
    /// </summary>
    public int MaxNeighborCandidates
    {
        get => _maxNeighborCandidates;
        init => _maxNeighborCandidates = Math.Clamp(value, 100, 10000);
    }
    private readonly int _maxNeighborCandidates = 1500;

    /// <summary>
    /// Maximum candidates to collect per bigram index lookup.
    /// Higher = more thorough search. Range: 100-10000. Default: 3000.
    /// </summary>
    public int MaxCandidatesPerBigram
    {
        get => _maxCandidatesPerBigram;
        init => _maxCandidatesPerBigram = Math.Clamp(value, 100, 10000);
    }
    private readonly int _maxCandidatesPerBigram = 3000;

    /// <summary>
    /// Maximum distance threshold for neighbor consideration.
    /// Higher = finds more distant neighbors. Range: 0.1-1.0. Default: 0.4.
    /// </summary>
    public float MaxNeighborDistance
    {
        get => _maxNeighborDistance;
        init => _maxNeighborDistance = Math.Clamp(value, 0.1f, 1.0f);
    }
    private readonly float _maxNeighborDistance = 0.4f;

    /// <summary>
    /// Multiplier for vector pre-filter threshold.
    /// Higher = fewer false negatives but more candidates pass to accurate distance.
    /// Range: 1.5-10.0. Default: 3.0.
    /// </summary>
    public float VectorPreFilterMultiplier
    {
        get => _vectorPreFilterMultiplier;
        init => _vectorPreFilterMultiplier = Math.Clamp(value, 1.5f, 10.0f);
    }
    private readonly float _vectorPreFilterMultiplier = 3.0f;

    // ═══════════════════════════════════════════════════════════════════════════
    // PATHFINDING PARAMETERS
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Beam width for pathfinding search.
    /// Higher = explores more paths, better results. Range: 2-100. Default: 15.
    /// </summary>
    public int BeamWidth
    {
        get => _beamWidth;
        init => _beamWidth = Math.Clamp(value, 2, 100);
    }
    private readonly int _beamWidth = 15;

    /// <summary>
    /// Maximum steps in a path before giving up.
    /// Higher = can find longer paths. Range: 4-50. Default: 12.
    /// </summary>
    public int MaxPathSteps
    {
        get => _maxPathSteps;
        init => _maxPathSteps = Math.Clamp(value, 4, 50);
    }
    private readonly int _maxPathSteps = 12;

    /// <summary>
    /// Distance threshold below which two words are considered "close enough".
    /// Lower = stricter quality requirement. Range: 0.05-0.5. Default: 0.15.
    /// </summary>
    public float DirectPathThreshold
    {
        get => _directPathThreshold;
        init => _directPathThreshold = Math.Clamp(value, 0.05f, 0.5f);
    }
    private readonly float _directPathThreshold = 0.15f;

    // ═══════════════════════════════════════════════════════════════════════════
    // DENSIFICATION (GAP FILLING)
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Whether to add intermediate words to fill large gaps in paths.
    /// </summary>
    public bool EnableDensification { get; init; } = true;

    /// <summary>
    /// Gap distance above which densification is attempted.
    /// Lower = more insertions, smoother paths. Range: 0.1-0.6. Default: 0.35.
    /// </summary>
    public float DensificationThreshold
    {
        get => _densificationThreshold;
        init => _densificationThreshold = Math.Clamp(value, 0.1f, 0.6f);
    }
    private readonly float _densificationThreshold = 0.35f;

    /// <summary>
    /// Maximum words to insert per gap.
    /// Higher = potentially smoother paths. Range: 1-10. Default: 2.
    /// </summary>
    public int MaxDensificationInsertions
    {
        get => _maxDensificationInsertions;
        init => _maxDensificationInsertions = Math.Clamp(value, 1, 10);
    }
    private readonly int _maxDensificationInsertions = 2;

    // ═══════════════════════════════════════════════════════════════════════════
    // CACHING
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Whether to cache computed neighbors and paths.
    /// Disable for memory-constrained environments.
    /// </summary>
    public bool EnableCaching { get; init; } = true;

    /// <summary>
    /// Maximum entries in the neighbor/path caches.
    /// Higher = better cache hit rate, more memory. Range: 100-100000. Default: 10000.
    /// </summary>
    public int CacheSize
    {
        get => _cacheSize;
        init => _cacheSize = Math.Clamp(value, 100, 100000);
    }
    private readonly int _cacheSize = 10000;

    // ═══════════════════════════════════════════════════════════════════════════
    // WARMUP
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Words to pre-compute neighbors for during warmup.
    /// More words = longer warmup, better first-query performance.
    /// </summary>
    public IReadOnlyList<string> WarmupWords { get; init; } = DefaultWarmupWords;

    private static readonly string[] DefaultWarmupWords = new[]
    {
        "love", "heart", "life", "time", "world", "night", "day", "light",
        "amor", "corazón", "vida", "tiempo", "mundo", "noche", "día", "luz",
        "liebe", "herz", "leben", "zeit", "welt", "nacht", "tag", "licht"
    };

    // ═══════════════════════════════════════════════════════════════════════════
    // CONVENIENCE METHODS
    // ═══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Create a config interpolated between two presets.
    /// Useful for smooth performance scaling.
    /// </summary>
    /// <param name="a">First config (t=0)</param>
    /// <param name="b">Second config (t=1)</param>
    /// <param name="t">Interpolation factor (0-1)</param>
    public static DictionaryPerformanceConfig Lerp(
        DictionaryPerformanceConfig a, 
        DictionaryPerformanceConfig b, 
        float t)
    {
        t = Math.Clamp(t, 0, 1);
        float Lf(float x, float y) => x + (y - x) * t;
        int Li(int x, int y) => (int)(x + (y - x) * t);

        return new DictionaryPerformanceConfig
        {
            MaxNeighborCandidates = Li(a.MaxNeighborCandidates, b.MaxNeighborCandidates),
            MaxCandidatesPerBigram = Li(a.MaxCandidatesPerBigram, b.MaxCandidatesPerBigram),
            MaxNeighborDistance = Lf(a.MaxNeighborDistance, b.MaxNeighborDistance),
            VectorPreFilterMultiplier = Lf(a.VectorPreFilterMultiplier, b.VectorPreFilterMultiplier),
            BeamWidth = Li(a.BeamWidth, b.BeamWidth),
            MaxPathSteps = Li(a.MaxPathSteps, b.MaxPathSteps),
            DirectPathThreshold = Lf(a.DirectPathThreshold, b.DirectPathThreshold),
            EnableDensification = t < 0.5f ? a.EnableDensification : b.EnableDensification,
            DensificationThreshold = Lf(a.DensificationThreshold, b.DensificationThreshold),
            MaxDensificationInsertions = Li(a.MaxDensificationInsertions, b.MaxDensificationInsertions),
            EnableCaching = t < 0.5f ? a.EnableCaching : b.EnableCaching,
            CacheSize = Li(a.CacheSize, b.CacheSize),
        };
    }

    /// <summary>
    /// Create a scaled version of this config.
    /// Scale above 1 = higher quality/slower; below 1 = lower quality/faster.
    /// </summary>
    /// <param name="scale">Performance scale factor (0.1 to 10.0)</param>
    public DictionaryPerformanceConfig WithScale(float scale)
    {
        scale = Math.Clamp(scale, 0.1f, 10f);
        
        return this with
        {
            MaxNeighborCandidates = (int)(MaxNeighborCandidates * scale),
            MaxCandidatesPerBigram = (int)(MaxCandidatesPerBigram * scale),
            BeamWidth = Math.Max(2, (int)(BeamWidth * scale)),
            MaxPathSteps = Math.Max(4, (int)(MaxPathSteps * scale)),
            CacheSize = (int)(CacheSize * scale),
        };
    }

    /// <summary>
    /// Human-readable description of this configuration.
    /// </summary>
    public override string ToString()
    {
        return $"PerformanceConfig(neighbors={MaxNeighborCandidates}, beam={BeamWidth}, steps={MaxPathSteps}, cache={EnableCaching})";
    }
}
