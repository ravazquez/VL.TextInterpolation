namespace VL.TextInterpolation;

/// <summary>
/// Computes word similarity based on orthographic (spelling) distance.
/// Uses Levenshtein edit distance for measuring how visually similar words are.
/// 
/// <para>
/// This creates beautiful visual transitions where spelling evolves smoothly:
/// "amor" (ES) → "amore" (IT) → "amour" (FR)
/// </para>
/// 
/// <remarks>
/// No external dependencies required. Ships as the default similarity provider.
/// </remarks>
/// </summary>
public sealed class OrthographicSimilarityProvider : IWordSimilarityProvider
{
    private readonly List<MultilingualWord> _words;
    private readonly HashSet<string> _supportedLanguages;
    
    /// <inheritdoc />
    public SimilarityMode Mode => SimilarityMode.Orthographic;
    
    /// <inheritdoc />
    public IReadOnlySet<string> SupportedLanguages => _supportedLanguages;
    
    /// <inheritdoc />
    public IEnumerable<MultilingualWord> AllWords => _words;
    
    /// <summary>
    /// Creates an empty provider. Use <see cref="WithWords"/> to add vocabulary.
    /// </summary>
    public OrthographicSimilarityProvider()
    {
        _words = new List<MultilingualWord>();
        _supportedLanguages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Creates a provider with the given word list.
    /// </summary>
    public OrthographicSimilarityProvider(IEnumerable<MultilingualWord> words)
    {
        _words = words.ToList();
        _supportedLanguages = _words.Select(w => w.Language).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Creates a new provider with additional words.
    /// </summary>
    public OrthographicSimilarityProvider WithWords(IEnumerable<MultilingualWord> words)
    {
        var combined = _words.Concat(words);
        return new OrthographicSimilarityProvider(combined);
    }
    
    /// <summary>
    /// Creates a new provider with words from a dictionary.
    /// </summary>
    /// <param name="wordsByLanguage">Dictionary mapping language codes to word lists.</param>
    public static OrthographicSimilarityProvider FromDictionary(
        IReadOnlyDictionary<string, IEnumerable<string>> wordsByLanguage)
    {
        var words = wordsByLanguage
            .SelectMany(kvp => kvp.Value.Select(w => MultilingualWord.Create(w, kvp.Key)));
        return new OrthographicSimilarityProvider(words);
    }
    
    /// <inheritdoc />
    public float ComputeDistance(string a, string b)
    {
        if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b)) return 0;
        if (string.IsNullOrEmpty(a)) return b.Length;
        if (string.IsNullOrEmpty(b)) return a.Length;
        
        // Normalize for comparison
        a = a.ToLowerInvariant();
        b = b.ToLowerInvariant();
        
        if (a == b) return 0;
        
        // Levenshtein distance
        return LevenshteinDistance(a, b);
    }
    
    /// <inheritdoc />
    public NearestWordResult FindNearest(string query, IReadOnlySet<string>? excludeLanguages = null)
    {
        return FindNearestN(query, 1, excludeLanguages).FirstOrDefault();
    }
    
    /// <inheritdoc />
    public IEnumerable<NearestWordResult> FindNearestN(string query, int count, IReadOnlySet<string>? excludeLanguages = null)
    {
        if (_words.Count == 0)
            return Enumerable.Empty<NearestWordResult>();
        
        query = query.ToLowerInvariant();
        
        return _words
            .Where(w => excludeLanguages == null || !excludeLanguages.Contains(w.Language))
            .Select(w => new NearestWordResult(w, ComputeDistance(query, w.Word)))
            .OrderBy(r => r.Distance)
            .Take(count);
    }
    
    /// <inheritdoc />
    public NearestWordResult InterpolateWord(string from, string to, float progress)
    {
        if (_words.Count == 0)
        {
            // No dictionary - return simple blend
            return new NearestWordResult(
                new MultilingualWord(progress < 0.5f ? from : to, "unknown"),
                0f);
        }
        
        from = from.ToLowerInvariant();
        to = to.ToLowerInvariant();
        
        // At boundaries, return source/target directly (preserving exact input)
        if (progress <= 0f)
        {
            // Return the original source word, detecting language if possible
            var sourceMatch = _words.FirstOrDefault(w => w.Word?.Equals(from, StringComparison.OrdinalIgnoreCase) == true);
            var lang = sourceMatch.Word != null ? sourceMatch.Language : "unknown";
            return new NearestWordResult(new MultilingualWord(from, lang), 0f);
        }
        
        if (progress >= 1f)
        {
            // Return the original target word, detecting language if possible
            var targetMatch = _words.FirstOrDefault(w => w.Word?.Equals(to, StringComparison.OrdinalIgnoreCase) == true);
            var lang = targetMatch.Word != null ? targetMatch.Language : "unknown";
            return new NearestWordResult(new MultilingualWord(to, lang), 0f);
        }
        
        // FIRST: Try to find a pre-defined cognate path through the dictionary
        // This now handles cross-cluster bridging when words share a semantic frame
        var cognatePath = MultilingualDictionaries.BuildCognatePath(from, to);
        
        if (cognatePath != null && cognatePath.Length >= 2)
        {
            // Walk the pre-defined path based on progress
            return WalkCognatePath(cognatePath, progress);
        }
        
        // FALLBACK: Build a cognate path using A* search (only for non-clustered words)
        var path = BuildCognatePath(from, to);
        
        if (path.Count == 0)
        {
            // No path found, return source or target based on progress
            return progress < 0.5f
                ? new NearestWordResult(new MultilingualWord(from, "unknown"), 0f)
                : new NearestWordResult(new MultilingualWord(to, "unknown"), 0f);
        }
        
        // Walk the path based on progress
        float pathPosition = progress * (path.Count - 1);
        int pathIndex = (int)Math.Floor(pathPosition);
        pathIndex = Math.Clamp(pathIndex, 0, path.Count - 1);
        
        return new NearestWordResult(path[pathIndex], 0f);
    }
    
    /// <summary>
    /// Walks a pre-defined cognate path, returning the word at the given progress.
    /// </summary>
    private NearestWordResult WalkCognatePath(string[] path, float progress)
    {
        if (path.Length == 0)
            return new NearestWordResult(new MultilingualWord("", "unknown"), 0f);
        
        if (path.Length == 1)
            return new NearestWordResult(new MultilingualWord(path[0], DetectLanguageForWord(path[0])), 0f);
        
        // Calculate position in path
        float pathPosition = progress * (path.Length - 1);
        int pathIndex = (int)Math.Round(pathPosition);
        pathIndex = Math.Clamp(pathIndex, 0, path.Length - 1);
        
        string word = path[pathIndex];
        string? lang = DetectLanguageForWord(word);
        
        return new NearestWordResult(new MultilingualWord(word, lang ?? "unknown"), 0f);
    }
    
    /// <summary>
    /// Detects the language for a word by looking it up in the dictionary.
    /// </summary>
    private string? DetectLanguageForWord(string word)
    {
        var match = _words.FirstOrDefault(w => w.Word?.Equals(word, StringComparison.OrdinalIgnoreCase) == true);
        return match.Word != null ? match.Language : null;
    }
    
    /// <summary>
    /// Builds a path of cognates from source word to target word using greedy best-first search.
    /// The path minimizes total edit distance while traversing through real dictionary words.
    /// </summary>
    private List<MultilingualWord> BuildCognatePath(string from, string to)
    {
        // Find source and target in dictionary (or use as-is)
        var sourceResult = FindNearest(from);
        var targetResult = FindNearest(to);
        
        var sourceWord = sourceResult.Distance <= 2 
            ? sourceResult.Word 
            : new MultilingualWord(from, "unknown");
        var targetWord = targetResult.Distance <= 2 
            ? targetResult.Word 
            : new MultilingualWord(to, "unknown");
        
        // If source and target are the same or very close, short path
        if (sourceWord.Word == targetWord.Word)
        {
            return new List<MultilingualWord> { sourceWord };
        }
        
        if (ComputeDistance(sourceWord.Word!, targetWord.Word!) <= 1)
        {
            return new List<MultilingualWord> { sourceWord, targetWord };
        }
        
        // Build path using A* search
        var path = FindShortestCognatePath(sourceWord, targetWord);
        
        return path;
    }
    
    /// <summary>
    /// A* search to find shortest path through cognate space.
    /// Uses a relaxed constraint to allow paths through cognates even when they don't
    /// strictly decrease edit distance (some cognate chains have equal distances).
    /// </summary>
    private List<MultilingualWord> FindShortestCognatePath(MultilingualWord source, MultilingualWord target)
    {
        var targetStr = target.Word!.ToLowerInvariant();
        var sourceStr = source.Word!.ToLowerInvariant();
        float totalDistance = ComputeDistance(sourceStr, targetStr);
        
        // Priority queue: (word, path, pathCost)
        var openSet = new PriorityQueue<(MultilingualWord word, List<MultilingualWord> path, float pathCost), float>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var bestCostTo = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        
        openSet.Enqueue((source, new List<MultilingualWord> { source }, 0f), totalDistance);
        bestCostTo[sourceStr] = 0f;
        
        int maxIterations = 1000;
        int iteration = 0;
        
        while (openSet.Count > 0 && iteration++ < maxIterations)
        {
            var (current, currentPath, currentCost) = openSet.Dequeue();
            var currentStr = current.Word!.ToLowerInvariant();
            
            // Reached target?
            if (currentStr == targetStr)
            {
                return currentPath;
            }
            
            float currentToTarget = ComputeDistance(currentStr, targetStr);
            if (currentToTarget <= 1)
            {
                currentPath.Add(target);
                return currentPath;
            }
            
            // Skip if we've found a better path to this node
            if (visited.Contains(currentStr))
                continue;
            visited.Add(currentStr);
            
            // Find neighbors: words close to current
            // Allow words that are close AND either closer to target or have orthographic similarity
            var neighbors = FindNearestN(currentStr, 50)
                .Where(n => !visited.Contains(n.Word.Word!))
                .Where(n => n.Distance > 0 && n.Distance <= 4) // Allow up to 4 edits for cognate steps
                .ToList();
            
            foreach (var neighbor in neighbors)
            {
                var neighborStr = neighbor.Word.Word!.ToLowerInvariant();
                float neighborToTarget = ComputeDistance(neighborStr, targetStr);
                
                // Cost = path length + slight preference for progress toward target
                float edgeCost = neighbor.Distance;
                float newCost = currentCost + edgeCost;
                
                // Only consider if: makes progress OR is cognate step (close to current)
                bool makesProgress = neighborToTarget < currentToTarget;
                bool isCognateStep = neighbor.Distance <= 3 && neighborToTarget <= currentToTarget + 2;
                
                if (!makesProgress && !isCognateStep)
                    continue;
                
                // Skip if we've found a better path to this neighbor
                if (bestCostTo.TryGetValue(neighborStr, out float existingCost) && newCost >= existingCost)
                    continue;
                
                bestCostTo[neighborStr] = newCost;
                
                var newPath = new List<MultilingualWord>(currentPath) { neighbor.Word };
                // Priority: actual path cost + heuristic (distance to target)
                float priority = newCost + neighborToTarget;
                openSet.Enqueue((neighbor.Word, newPath, newCost), priority);
            }
        }
        
        // No path found through cognates, return direct jump
        return new List<MultilingualWord> { source, target };
    }
    
    /// <summary>
    /// Interpolates two strings character by character (fallback only).
    /// </summary>
    private static string InterpolateStrings(string from, string to, float progress)
    {
        return progress < 0.5f ? from : to;
    }
    
    /// <summary>
    /// Computes Levenshtein edit distance between two strings.
    /// </summary>
    private static int LevenshteinDistance(string a, string b)
    {
        int[,] d = new int[a.Length + 1, b.Length + 1];
        
        for (int i = 0; i <= a.Length; i++)
            d[i, 0] = i;
        
        for (int j = 0; j <= b.Length; j++)
            d[0, j] = j;
        
        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }
        
        return d[a.Length, b.Length];
    }
}
