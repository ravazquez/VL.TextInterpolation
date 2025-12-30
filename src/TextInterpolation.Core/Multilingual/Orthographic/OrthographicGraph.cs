namespace VL.TextInterpolation.Orthographic;

/// <summary>
/// A graph-based orthographic pathfinder that can find paths between ANY two words
/// by searching through a large multilingual vocabulary.
/// 
/// <para>
/// Uses the same word database as PhoneticGraph but measures distance by
/// spelling similarity (normalized Levenshtein) instead of sound similarity.
/// This creates visually smooth transitions between words.
/// </para>
/// 
/// <para>
/// Example: "noche" → "noire" → "noir" → "night" (spelling evolves smoothly)
/// </para>
/// </summary>
public class OrthographicGraph
{
    private readonly HashSet<string> _words;
    private readonly Dictionary<string, HashSet<string>> _prefixIndex;  // First 2-3 chars
    private readonly Dictionary<string, HashSet<string>> _suffixIndex;  // Last 2-3 chars
    private readonly Dictionary<string, HashSet<string>> _lengthIndex;  // By word length
    
    // Cache for computed neighbors
    private readonly Dictionary<string, List<(string word, float distance)>> _neighborCache;
    
    // Cache for computed paths (from:to -> path)
    private readonly Dictionary<string, List<string>> _pathCache;
    
    // Configuration
    private const int MaxNeighborsToConsider = 200;
    private const int BeamWidth = 15;
    private const float MaxNeighborDistance = 0.6f;
    
    /// <summary>
    /// Creates a new orthographic graph from a word list.
    /// </summary>
    public OrthographicGraph(IEnumerable<string> words)
    {
        _words = new HashSet<string>(words, StringComparer.OrdinalIgnoreCase);
        _prefixIndex = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        _suffixIndex = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        _lengthIndex = new Dictionary<string, HashSet<string>>();
        _neighborCache = new Dictionary<string, List<(string, float)>>(StringComparer.OrdinalIgnoreCase);
        _pathCache = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        
        BuildIndex();
    }
    
    /// <summary>
    /// Total words in the graph.
    /// </summary>
    public int WordCount => _words.Count;
    
    /// <summary>
    /// Whether a word exists in the graph.
    /// </summary>
    public bool Contains(string word) => _words.Contains(word);
    
    private void BuildIndex()
    {
        foreach (var word in _words)
        {
            if (word.Length < 2) continue;
            
            // Index by prefix (first 2 chars)
            var prefix = word[..Math.Min(2, word.Length)].ToLowerInvariant();
            if (!_prefixIndex.TryGetValue(prefix, out var prefixSet))
            {
                prefixSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                _prefixIndex[prefix] = prefixSet;
            }
            prefixSet.Add(word);
            
            // Index by suffix (last 2 chars)
            var suffix = word[^Math.Min(2, word.Length)..].ToLowerInvariant();
            if (!_suffixIndex.TryGetValue(suffix, out var suffixSet))
            {
                suffixSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                _suffixIndex[suffix] = suffixSet;
            }
            suffixSet.Add(word);
            
            // Index by length (±2)
            var lengthKey = word.Length.ToString();
            if (!_lengthIndex.TryGetValue(lengthKey, out var lengthSet))
            {
                lengthSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                _lengthIndex[lengthKey] = lengthSet;
            }
            lengthSet.Add(word);
        }
    }
    
    /// <summary>
    /// Finds a path between two words through orthographically similar intermediates.
    /// Uses bidirectional greedy beam search.
    /// </summary>
    public List<string>? FindPath(string from, string to, int maxSteps = 15)
    {
        from = from.ToLowerInvariant().Trim();
        to = to.ToLowerInvariant().Trim();
        
        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
            return null;
        
        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return new List<string> { from };
        
        // Check path cache first
        var cacheKey = $"{from}:{to}";
        if (_pathCache.TryGetValue(cacheKey, out var cachedPath))
            return new List<string>(cachedPath); // Return copy
        
        // Direct connection check
        float directDist = NormalizedEditDistance(from, to);
        if (directDist < 0.3f)
        {
            var directPath = new List<string> { from, to };
            _pathCache[cacheKey] = directPath;
            return directPath;
        }
        
        // Bidirectional beam search
        var result = BidirectionalBeamSearch(from, to, maxSteps);
        
        // Cache the result if found
        if (result != null)
            _pathCache[cacheKey] = result;
        
        return result;
    }
    
    private List<string>? BidirectionalBeamSearch(string from, string to, int maxSteps)
    {
        var forwardFrontier = new List<(string word, List<string> path, float totalDist)>
        {
            (from, new List<string> { from }, 0f)
        };
        
        var backwardFrontier = new List<(string word, List<string> path, float totalDist)>
        {
            (to, new List<string> { to }, 0f)
        };
        
        var forwardVisited = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [from] = new List<string> { from }
        };
        
        var backwardVisited = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [to] = new List<string> { to }
        };
        
        List<string>? bestPath = null;
        float bestScore = float.MaxValue;
        
        int stepsPerDirection = maxSteps / 2;
        
        for (int step = 0; step < stepsPerDirection; step++)
        {
            // Expand forward
            forwardFrontier = ExpandFrontier(forwardFrontier, to, forwardVisited, BeamWidth);
            
            // Check for meeting points
            foreach (var (word, fPath, _) in forwardFrontier)
            {
                if (backwardVisited.TryGetValue(word, out var bPath))
                {
                    var combined = CombinePaths(fPath, bPath);
                    float score = ScorePath(combined);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPath = combined;
                    }
                }
            }
            
            if (bestPath != null && step >= 2)
                break; // Found a reasonable path
            
            // Expand backward
            backwardFrontier = ExpandFrontier(backwardFrontier, from, backwardVisited, BeamWidth);
            
            // Check for meeting points again
            foreach (var (word, bPath, _) in backwardFrontier)
            {
                if (forwardVisited.TryGetValue(word, out var fPath))
                {
                    var combined = CombinePaths(fPath, bPath);
                    float score = ScorePath(combined);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPath = combined;
                    }
                }
            }
            
            if (bestPath != null && step >= 2)
                break;
        }
        
        // If no meeting point, try to connect closest endpoints
        if (bestPath == null && forwardFrontier.Count > 0 && backwardFrontier.Count > 0)
        {
            var bestForward = forwardFrontier.OrderBy(f => NormalizedEditDistance(f.word, to)).First();
            var bestBackward = backwardFrontier.OrderBy(b => NormalizedEditDistance(b.word, from)).First();
            
            // Connect them
            var combined = new List<string>(bestForward.path);
            for (int i = bestBackward.path.Count - 1; i >= 0; i--)
            {
                if (!combined[^1].Equals(bestBackward.path[i], StringComparison.OrdinalIgnoreCase))
                    combined.Add(bestBackward.path[i]);
            }
            bestPath = combined;
        }
        
        return bestPath;
    }
    
    private List<(string word, List<string> path, float totalDist)> ExpandFrontier(
        List<(string word, List<string> path, float totalDist)> frontier,
        string goal,
        Dictionary<string, List<string>> visited,
        int beamWidth)
    {
        var candidates = new List<(string word, List<string> path, float totalDist, float heuristic)>();
        
        foreach (var (currentWord, currentPath, currentDist) in frontier)
        {
            var neighbors = FindNeighbors(currentWord, MaxNeighborsToConsider);
            
            foreach (var (neighbor, dist) in neighbors)
            {
                if (visited.ContainsKey(neighbor))
                    continue;
                
                var newPath = new List<string>(currentPath) { neighbor };
                float newDist = currentDist + dist;
                float heuristic = NormalizedEditDistance(neighbor, goal);
                
                candidates.Add((neighbor, newPath, newDist, heuristic));
                visited[neighbor] = newPath;
            }
        }
        
        // Select best candidates (lowest total distance + heuristic)
        return candidates
            .OrderBy(c => c.totalDist + c.heuristic * 0.5f)
            .Take(beamWidth)
            .Select(c => (c.word, c.path, c.totalDist))
            .ToList();
    }
    
    private static List<string> CombinePaths(List<string> forward, List<string> backward)
    {
        var result = new List<string>(forward);
        
        // Add backward path in reverse, skipping the meeting point
        for (int i = backward.Count - 2; i >= 0; i--)
        {
            result.Add(backward[i]);
        }
        
        return result;
    }
    
    private float ScorePath(List<string> path)
    {
        if (path.Count < 2) return 0;
        
        float totalDist = 0;
        for (int i = 0; i < path.Count - 1; i++)
        {
            totalDist += NormalizedEditDistance(path[i], path[i + 1]);
        }
        
        // Penalize very long paths
        return totalDist + path.Count * 0.05f;
    }
    
    /// <summary>
    /// Finds orthographically similar words to the given word.
    /// Uses fast candidate filtering to avoid scanning millions of words.
    /// </summary>
    public List<(string word, float distance)> FindNeighbors(string word, int maxCount = 50)
    {
        word = word.ToLowerInvariant();
        
        if (_neighborCache.TryGetValue(word, out var cached))
            return cached.Take(maxCount).ToList();
        
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int wordLen = word.Length;
        
        // FAST candidate collection - limit per source to avoid explosion
        const int maxPerSource = 500;
        
        // Get candidates by prefix (most selective)
        if (word.Length >= 2)
        {
            var prefix = word[..2];
            if (_prefixIndex.TryGetValue(prefix, out var prefixWords))
            {
                // Only add words within length range
                foreach (var w in prefixWords)
                {
                    if (Math.Abs(w.Length - wordLen) <= 3)
                    {
                        candidates.Add(w);
                        if (candidates.Count >= maxPerSource) break;
                    }
                }
            }
        }
        
        // Get candidates by suffix (if we need more)
        if (candidates.Count < maxPerSource && word.Length >= 2)
        {
            var suffix = word[^2..];
            if (_suffixIndex.TryGetValue(suffix, out var suffixWords))
            {
                foreach (var w in suffixWords)
                {
                    if (Math.Abs(w.Length - wordLen) <= 3)
                    {
                        candidates.Add(w);
                        if (candidates.Count >= maxPerSource * 2) break;
                    }
                }
            }
        }
        
        // Only add by length if we have very few candidates
        if (candidates.Count < 100)
        {
            // Just same length ±1
            for (int len = Math.Max(2, wordLen - 1); len <= wordLen + 1; len++)
            {
                if (_lengthIndex.TryGetValue(len.ToString(), out var lengthWords))
                {
                    int added = 0;
                    foreach (var w in lengthWords)
                    {
                        candidates.Add(w);
                        if (++added >= 200) break;
                    }
                }
            }
        }
        
        // Compute distances and filter
        var neighbors = candidates
            .Where(w => !w.Equals(word, StringComparison.OrdinalIgnoreCase))
            .Select(w => (word: w, distance: NormalizedEditDistance(word, w)))
            .Where(x => x.distance <= MaxNeighborDistance)
            .OrderBy(x => x.distance)
            .Take(maxCount * 2) // Cache more than needed
            .ToList();
        
        _neighborCache[word] = neighbors;
        
        return neighbors.Take(maxCount).ToList();
    }
    
    /// <summary>
    /// Computes normalized Levenshtein distance between two strings.
    /// Returns 0 for identical strings, 1 for completely different.
    /// </summary>
    public static float NormalizedEditDistance(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return 0;
        if (string.IsNullOrEmpty(s1)) return 1;
        if (string.IsNullOrEmpty(s2)) return 1;
        if (s1.Equals(s2, StringComparison.OrdinalIgnoreCase)) return 0;
        
        s1 = s1.ToLowerInvariant();
        s2 = s2.ToLowerInvariant();
        
        int len1 = s1.Length;
        int len2 = s2.Length;
        
        // Use single-row optimization for memory efficiency
        var prev = new int[len2 + 1];
        var curr = new int[len2 + 1];
        
        for (int j = 0; j <= len2; j++)
            prev[j] = j;
        
        for (int i = 1; i <= len1; i++)
        {
            curr[0] = i;
            for (int j = 1; j <= len2; j++)
            {
                int cost = s1[i - 1] == s2[j - 1] ? 0 : 1;
                curr[j] = Math.Min(
                    Math.Min(curr[j - 1] + 1, prev[j] + 1),
                    prev[j - 1] + cost
                );
            }
            (prev, curr) = (curr, prev);
        }
        
        int maxLen = Math.Max(len1, len2);
        return (float)prev[len2] / maxLen;
    }
}
