using System.Runtime.CompilerServices;

namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// A graph-based phonetic pathfinder that can find paths between ANY two words
/// by searching through the entire IPA database.
/// 
/// <para>
/// Unlike the cluster-based approach, this doesn't require predefined cognate clusters.
/// It treats all words in the IPA database as nodes in a graph, connected by
/// phonetic similarity, and finds optimal paths using greedy beam search.
/// </para>
/// 
/// <para>
/// Performance: Uses pre-computed PhoneticVectors for O(1) distance calculations
/// instead of O(n*m) Levenshtein-based distance. This enables real-time pathfinding.
/// </para>
/// </summary>
public class PhoneticGraph
{
    private readonly Dictionary<string, string> _wordToIpa;
    private readonly Dictionary<string, List<string>> _bigramIndex; // a word adds each bigram once, so no dupes
    private readonly Dictionary<string, string> _ipaToWord; // Reverse lookup
    
    // Pre-computed vectors for O(1) distance
    private readonly string[] _wordList;           // Index -> word
    private readonly PhoneticVector[] _vectors;    // Index -> pre-computed vector
    private readonly Dictionary<string, int> _wordToIndex; // word -> index
    
    // Cache for computed neighbors
    private readonly Dictionary<string, List<(string word, float distance)>> _neighborCache;
    
    // Cache for computed paths (from:to -> path)
    private readonly Dictionary<string, List<string>> _pathCache;
    
    /// <summary>
    /// Creates a new phonetic graph from the IPA database.
    /// Pre-computes phonetic vectors for fast distance calculation.
    /// </summary>
    public PhoneticGraph(Dictionary<string, string> wordToIpa)
    {
        _wordToIpa = new Dictionary<string, string>(wordToIpa, StringComparer.OrdinalIgnoreCase);
        _bigramIndex = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        _ipaToWord = new Dictionary<string, string>(StringComparer.Ordinal);
        _neighborCache = new Dictionary<string, List<(string, float)>>(StringComparer.OrdinalIgnoreCase);
        _pathCache = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        
        // Pre-compute vectors for all words
        var wordCount = wordToIpa.Count;
        _wordList = new string[wordCount];
        _vectors = new PhoneticVector[wordCount];
        _wordToIndex = new Dictionary<string, int>(wordCount, StringComparer.OrdinalIgnoreCase);
        
        var ipaList = new string[wordCount];
        int index = 0;
        foreach (var (word, ipa) in wordToIpa)
        {
            _wordList[index] = word;
            ipaList[index] = ipa;
            _wordToIndex[word] = index;
            index++;
        }

        // Vector precompute is embarrassingly parallel (1.9M IPA parses on the full dataset).
        Parallel.For(0, wordCount, i => _vectors[i] = new PhoneticVector(ipaList[i]));

        BuildIndex();
    }
    
    /// <summary>
    /// Total words in the graph.
    /// </summary>
    public int WordCount => _wordToIpa.Count;
    
    /// <summary>
    /// Gets all words in the graph.
    /// </summary>
    public IEnumerable<string> GetAllWords() => _wordList;
    
    /// <summary>
    /// Builds the bigram index for fast neighbor lookup.
    /// </summary>
    private void BuildIndex()
    {
        foreach (var (word, ipa) in _wordToIpa)
        {
            // Store reverse lookup (first word wins for duplicate IPAs)
            if (!_ipaToWord.ContainsKey(ipa))
                _ipaToWord[ipa] = word;
            
            // Index by IPA bigrams
            var bigrams = GetBigrams(ipa);
            foreach (var bigram in bigrams)
            {
                if (!_bigramIndex.TryGetValue(bigram, out var words))
                {
                    words = new List<string>();
                    _bigramIndex[bigram] = words;
                }
                words.Add(word);
            }
        }
    }
    
    /// <summary>
    /// Extracts bigrams from an IPA string.
    /// </summary>
    private static HashSet<string> GetBigrams(string ipa)
    {
        var bigrams = new HashSet<string>();
        
        // Normalize: remove stress marks and length markers for indexing
        var normalized = ipa.Replace("ˈ", "").Replace("ˌ", "").Replace("ː", "");
        
        for (int i = 0; i < normalized.Length - 1; i++)
        {
            bigrams.Add(normalized.Substring(i, 2));
        }
        
        // Also add unigrams for short words
        foreach (char c in normalized)
        {
            bigrams.Add(c.ToString());
        }
        
        return bigrams;
    }
    
    /// <summary>
    /// Gets the pre-computed vector for a word, or computes one on-the-fly.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private PhoneticVector GetVector(string word)
    {
        if (_wordToIndex.TryGetValue(word, out var index))
            return _vectors[index];
        
        // Not in database - compute on-the-fly
        if (_wordToIpa.TryGetValue(word, out var ipa))
            return new PhoneticVector(ipa);
        
        // Unknown word - transcribe first
        var transcriber = new IpaTranscriber();
        return new PhoneticVector(transcriber.Transcribe(word));
    }
    
    /// <summary>
    /// Gets the IPA for a word, transcribing if necessary.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string GetIpa(string word)
    {
        if (_wordToIpa.TryGetValue(word, out var ipa))
            return ipa;
        return new IpaTranscriber().Transcribe(word);
    }
    
    /// <summary>
    /// Finds phonetically similar words (neighbors in the graph).
    /// Two-stage approach: vector distance for fast pre-filtering, then accurate PhoneticDistance.
    /// </summary>
    public List<(string word, float distance)> FindNeighbors(string word, int maxCount = 50, float maxDistance = 0.5f)
    {
        // Check cache
        var cacheKey = $"{word}:{maxCount}:{maxDistance:F2}";
        if (_neighborCache.TryGetValue(cacheKey, out var cached))
            return cached;
        
        var sourceIpa = GetIpa(word);
        var sourceVector = GetVector(word);
        var sourceLen = sourceIpa.Length;
        
        // Get bigrams for source
        var sourceBigrams = GetBigrams(sourceIpa);
        
        // STAGE 1: Bigram-based candidate collection with length filtering
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        const int maxCandidatesPerBigram = 3000;
        const int maxTotalCandidates = 1500;
        
        foreach (var bigram in sourceBigrams)
        {
            if (bigram.Length < 2) continue;
            
            if (_bigramIndex.TryGetValue(bigram, out var words))
            {
                int added = 0;
                foreach (var w in words)
                {
                    if (w.Equals(word, StringComparison.OrdinalIgnoreCase))
                        continue;
                    
                    // Quick length filter
                    if (_wordToIpa.TryGetValue(w, out var wIpa))
                    {
                        var lenDiff = Math.Abs(wIpa.Length - sourceLen);
                        if (lenDiff > sourceLen * 0.5 + 3)
                            continue;
                    }
                    
                    candidates.Add(w);
                    if (++added >= maxCandidatesPerBigram) break;
                }
            }
            
            if (candidates.Count >= maxTotalCandidates) break;
        }
        
        // STAGE 2: Vector pre-filter (generous threshold to avoid false negatives)
        var vectorFiltered = new List<(string word, int idx)>();
        float vectorThresholdSq = (maxDistance * 3f) * (maxDistance * 3f); // 3x the final threshold
        
        foreach (var candidate in candidates)
        {
            if (!_wordToIndex.TryGetValue(candidate, out var candidateIdx))
                continue;
            
            var distSq = PhoneticVector.DistanceSquared(in sourceVector, in _vectors[candidateIdx]);
            if (distSq <= vectorThresholdSq)
            {
                vectorFiltered.Add((candidate, candidateIdx));
            }
        }
        
        // STAGE 3: Accurate PhoneticDistance for final ranking (on filtered set)
        var neighbors = new List<(string word, float distance)>();
        
        foreach (var (candidate, idx) in vectorFiltered)
        {
            if (!_wordToIpa.TryGetValue(candidate, out var candidateIpa))
                continue;
            
            // Use REAL phonetic distance for accuracy
            var distance = PhoneticDistance.Calculate(sourceIpa, candidateIpa);
            
            if (distance <= maxDistance)
            {
                neighbors.Add((candidate, distance));
            }
        }
        
        // Sort by distance and limit
        var result = neighbors
            .OrderBy(n => n.distance)
            .Take(maxCount)
            .ToList();
        
        _neighborCache[cacheKey] = result;
        return result;
    }
    
    /// <summary>
    /// Finds a phonetic path between any two words using bidirectional beam search.
    /// Explores from both ends to find richer intermediate paths.
    /// </summary>
    /// <param name="from">Source word</param>
    /// <param name="to">Target word</param>
    /// <param name="maxSteps">Maximum path length</param>
    /// <param name="beamWidth">Number of candidates to consider at each step</param>
    /// <returns>Path of words from source to target, or null if no path found</returns>
    public List<string>? FindPath(string from, string to, int maxSteps = 12, int beamWidth = 15)
    {
        // Check path cache first
        var cacheKey = $"{from.ToLowerInvariant()}:{to.ToLowerInvariant()}";
        if (_pathCache.TryGetValue(cacheKey, out var cachedPath))
            return new List<string>(cachedPath); // Return copy
        
        // Get IPA for source and target
        var sourceIpa = GetIpa(from);
        var targetIpa = GetIpa(to);
        
        // Direct distance
        float directDistance = PhoneticDistance.Calculate(sourceIpa, targetIpa);
        
        // If very close, just return direct path
        if (directDistance < 0.15f)
            return new List<string> { from, to };
        
        // BIDIRECTIONAL SEARCH: Build paths from both ends and find meeting points
        var forwardPaths = new List<List<string>> { new() { from } };
        var backwardPaths = new List<List<string>> { new() { to } };
        var forwardVisited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
        var backwardVisited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { to };
        
        // Fewer expansion steps for speed (4 from each end = 8 total coverage)
        int halfSteps = 4;
        List<string>? bestPath = null;
        
        for (int step = 0; step < halfSteps; step++)
        {
            // Expand forward paths
            forwardPaths = ExpandPaths(forwardPaths, targetIpa, forwardVisited, beamWidth, maxNeighborDist: 0.30f);
            
            // Early termination: check if forward reached backward frontier
            foreach (var fPath in forwardPaths)
            {
                if (backwardVisited.Contains(fPath[^1]))
                {
                    // Found meeting point!
                    var meeting = fPath[^1];
                    var bPath = backwardPaths.FirstOrDefault(p => p[^1].Equals(meeting, StringComparison.OrdinalIgnoreCase))
                        ?? backwardPaths.FirstOrDefault(p => p.Contains(meeting, StringComparer.OrdinalIgnoreCase));
                    
                    if (bPath != null)
                    {
                        bestPath = MergeAtMeetingPoint(fPath, bPath, meeting);
                        break;
                    }
                }
            }
            if (bestPath != null) break;
            
            // Expand backward paths  
            backwardPaths = ExpandPaths(backwardPaths, sourceIpa, backwardVisited, beamWidth, maxNeighborDist: 0.30f);
            
            // Early termination: check if backward reached forward frontier
            foreach (var bPath in backwardPaths)
            {
                if (forwardVisited.Contains(bPath[^1]))
                {
                    var meeting = bPath[^1];
                    var fPath = forwardPaths.FirstOrDefault(p => p[^1].Equals(meeting, StringComparison.OrdinalIgnoreCase))
                        ?? forwardPaths.FirstOrDefault(p => p.Contains(meeting, StringComparer.OrdinalIgnoreCase));
                    
                    if (fPath != null)
                    {
                        bestPath = MergeAtMeetingPoint(fPath, bPath, meeting);
                        break;
                    }
                }
            }
            if (bestPath != null) break;
        }
        
        // Find best connection between forward and backward paths if not already found
        if (bestPath == null)
            bestPath = FindBestConnection(forwardPaths, backwardPaths, forwardVisited, backwardVisited);
        
        if (bestPath == null || bestPath.Count < 2)
        {
            // Fallback to simple greedy
            bestPath = GreedyPath(from, to, sourceIpa, targetIpa, maxSteps, beamWidth);
        }
        
        // Ensure endpoints
        if (!bestPath[0].Equals(from, StringComparison.OrdinalIgnoreCase))
            bestPath.Insert(0, from);
        if (!bestPath[^1].Equals(to, StringComparison.OrdinalIgnoreCase))
            bestPath.Add(to);
        
        // Final densification pass (only for large gaps)
        var visited = new HashSet<string>(bestPath, StringComparer.OrdinalIgnoreCase);
        bestPath = DensifyPath(bestPath, visited);
        
        // Cache the result
        _pathCache[cacheKey] = bestPath;
        
        return bestPath;
    }
    
    /// <summary>
    /// Expands a set of paths by one step each.
    /// </summary>
    private List<List<string>> ExpandPaths(List<List<string>> paths, string targetIpa, 
        HashSet<string> visited, int beamWidth, float maxNeighborDist)
    {
        var newPaths = new List<(List<string> path, float score)>();
        
        foreach (var path in paths)
        {
            var current = path[^1];
            var currentIpa = GetIpa(current);
            var currentDist = PhoneticDistance.Calculate(currentIpa, targetIpa);
            
            // Smaller neighbor search for speed
            var neighbors = FindNeighbors(current, beamWidth, maxNeighborDist);
            
            foreach (var (neighbor, stepDist) in neighbors)
            {
                if (visited.Contains(neighbor)) continue;
                
                var neighborIpa = GetIpa(neighbor);
                var distToTarget = PhoneticDistance.Calculate(neighborIpa, targetIpa);
                
                // Allow some steps that don't strictly improve (for exploration)
                if (distToTarget > currentDist + 0.1f) continue;
                
                var newPath = new List<string>(path) { neighbor };
                
                // Score: prefer paths that make progress but take small steps
                float progress = currentDist - distToTarget;
                float score = progress / (stepDist + 0.1f); // Reward small steps with good progress
                
                newPaths.Add((newPath, score));
            }
        }
        
        // Keep top paths by score, but also ensure diversity
        var result = new List<List<string>>();
        var endpointsSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var (path, score) in newPaths.OrderByDescending(p => p.score))
        {
            var endpoint = path[^1];
            if (endpointsSeen.Count < beamWidth / 2 || !endpointsSeen.Contains(endpoint))
            {
                result.Add(path);
                endpointsSeen.Add(endpoint);
                visited.Add(endpoint);
                
                if (result.Count >= beamWidth) break;
            }
        }
        
        // If no expansion possible, keep original paths
        return result.Count > 0 ? result : paths;
    }
    
    /// <summary>
    /// Merges a forward and backward path at a meeting point.
    /// </summary>
    private static List<string> MergeAtMeetingPoint(List<string> forwardPath, List<string> backwardPath, string meetingPoint)
    {
        var result = new List<string>(forwardPath);
        
        // Find meeting point in backward path and add everything after it (in reverse)
        int meetingIdx = backwardPath.FindIndex(w => w.Equals(meetingPoint, StringComparison.OrdinalIgnoreCase));
        
        // Add backward path in reverse, starting from before the meeting point
        for (int i = meetingIdx - 1; i >= 0; i--)
        {
            if (!result[^1].Equals(backwardPath[i], StringComparison.OrdinalIgnoreCase))
                result.Add(backwardPath[i]);
        }
        
        return result;
    }
    
    /// <summary>
    /// Finds the best way to connect forward and backward paths.
    /// </summary>
    private List<string>? FindBestConnection(List<List<string>> forwardPaths, List<List<string>> backwardPaths,
        HashSet<string> forwardVisited, HashSet<string> backwardVisited)
    {
        var bestPath = (List<string>?)null;
        float bestScore = float.MinValue;
        
        foreach (var fPath in forwardPaths)
        {
            var fEnd = fPath[^1];
            var fEndIpa = GetIpa(fEnd);
            
            foreach (var bPath in backwardPaths)
            {
                var bEnd = bPath[^1];
                var bEndIpa = GetIpa(bEnd);
                
                // Distance between the two frontier endpoints
                var gapDist = PhoneticDistance.Calculate(fEndIpa, bEndIpa);
                
                // Score: longer paths with smaller gaps are better
                int pathLength = fPath.Count + bPath.Count;
                float score = pathLength - gapDist * 5f;
                
                if (score > bestScore)
                {
                    bestScore = score;
                    
                    // Merge paths (backward path needs to be reversed)
                    var merged = new List<string>(fPath);
                    for (int i = bPath.Count - 1; i >= 0; i--)
                    {
                        if (!merged[^1].Equals(bPath[i], StringComparison.OrdinalIgnoreCase))
                            merged.Add(bPath[i]);
                    }
                    bestPath = merged;
                }
            }
        }
        
        return bestPath;
    }
    
    /// <summary>
    /// Simple greedy path as fallback.
    /// </summary>
    private List<string> GreedyPath(string from, string to, string sourceIpa, string targetIpa, 
        int maxSteps, int beamWidth)
    {
        var path = new List<string> { from };
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
        var current = from;
        var currentIpa = sourceIpa;
        var currentDist = PhoneticDistance.Calculate(sourceIpa, targetIpa);
        
        for (int step = 0; step < maxSteps - 1 && currentDist > 0.15f; step++)
        {
            var neighbors = FindNeighbors(current, beamWidth, 0.35f);
            
            var best = neighbors
                .Where(n => !visited.Contains(n.word))
                .Select(n => (n.word, dist: PhoneticDistance.Calculate(GetIpa(n.word), targetIpa)))
                .Where(n => n.dist < currentDist)
                .OrderBy(n => n.dist)
                .FirstOrDefault();
            
            if (best.word == null) break;
            
            path.Add(best.word);
            visited.Add(best.word);
            current = best.word;
            currentIpa = GetIpa(current);
            currentDist = best.dist;
        }
        
        path.Add(to);
        return path;
    }
    
    /// <summary>
    /// Tries to add intermediate words between steps that are too large.
    /// </summary>
    private List<string> DensifyPath(List<string> path, HashSet<string> visited)
    {
        if (path.Count < 2) return path;
        
        const float gapThreshold = 0.35f; // Only fill very large gaps
        const int maxInsertions = 2; // Max words to insert per gap
        
        var densified = new List<string> { path[0] };
        
        for (int i = 0; i < path.Count - 1; i++)
        {
            var fromWord = path[i];
            var toWord = path[i + 1];
            var fromIpa = GetIpa(fromWord);
            var toIpa = GetIpa(toWord);
            var gapDistance = PhoneticDistance.Calculate(fromIpa, toIpa);
            
            if (gapDistance > gapThreshold)
            {
                // Try to find intermediate words
                var intermediates = FindIntermediates(fromWord, toWord, fromIpa, toIpa, visited, maxInsertions);
                foreach (var word in intermediates)
                {
                    densified.Add(word);
                    visited.Add(word);
                }
            }
            
            densified.Add(toWord);
        }
        
        return densified;
    }
    
    /// <summary>
    /// Finds intermediate words between two points in phonetic space.
    /// </summary>
    private List<string> FindIntermediates(string fromWord, string toWord, string fromIpa, string toIpa, 
        HashSet<string> visited, int maxCount)
    {
        var fromDist = PhoneticDistance.Calculate(fromIpa, toIpa);
        if (fromDist < 0.25f) return new List<string>();
        
        // Find candidates near both endpoints (smaller search)
        var fromNeighbors = FindNeighbors(fromWord, 30, 0.35f);
        var toNeighbors = FindNeighbors(toWord, 30, 0.35f);
        
        // Score candidates by how well they split the gap
        var candidates = new List<(string word, float score)>();
        var allCandidates = fromNeighbors.Select(n => n.word)
            .Concat(toNeighbors.Select(n => n.word))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        
        foreach (var candidate in allCandidates)
        {
            if (visited.Contains(candidate)) continue;
            if (candidate.Equals(fromWord, StringComparison.OrdinalIgnoreCase)) continue;
            if (candidate.Equals(toWord, StringComparison.OrdinalIgnoreCase)) continue;
            
            var candidateIpa = GetIpa(candidate);
            var distFromStart = PhoneticDistance.Calculate(fromIpa, candidateIpa);
            var distToEnd = PhoneticDistance.Calculate(candidateIpa, toIpa);
            
            // Must be between the two points (triangle inequality)
            if (distFromStart >= fromDist || distToEnd >= fromDist)
                continue;
            
            // Score by how close to the midpoint
            float idealMidDist = fromDist / 2f;
            float midpointError = Math.Abs(distFromStart - idealMidDist);
            float score = 1f / (1f + midpointError * 5f);
            
            candidates.Add((candidate, score));
        }
        
        // Return top candidates
        return candidates
            .OrderByDescending(c => c.score)
            .Take(maxCount)
            .Select(c => c.word)
            .ToList();
    }
    
    /// <summary>
    /// Finds a path with a target number of steps.
    /// </summary>
    public List<string>? FindPathWithSteps(string from, string to, int targetSteps)
    {
        var path = FindPath(from, to, targetSteps * 2);
        
        if (path == null || path.Count <= 2)
            return path;
        
        // If path is longer than target, subsample
        if (path.Count > targetSteps)
        {
            var subsampled = new List<string> { path[0] };
            var step = (float)(path.Count - 1) / (targetSteps - 1);
            
            for (int i = 1; i < targetSteps - 1; i++)
            {
                var index = (int)(i * step);
                subsampled.Add(path[index]);
            }
            
            subsampled.Add(path[^1]);
            return subsampled;
        }
        
        return path;
    }
    
    private static List<string> ReconstructPath(Dictionary<string, string> cameFrom, string current)
    {
        var path = new List<string> { current };
        
        while (cameFrom.TryGetValue(current, out var prev))
        {
            path.Insert(0, prev);
            current = prev;
        }
        
        return path;
    }
    
    /// <summary>
    /// Gets detailed information about a path.
    /// </summary>
    public List<PathNode> AnalyzePath(List<string> path)
    {
        var result = new List<PathNode>();
        
        for (int i = 0; i < path.Count; i++)
        {
            var word = path[i];
            var ipa = GetIpa(word);
            
            float distanceToNext = 0;
            if (i < path.Count - 1)
            {
                var nextIpa = GetIpa(path[i + 1]);
                distanceToNext = PhoneticDistance.Calculate(ipa, nextIpa);
            }
            
            result.Add(new PathNode(word, ipa, distanceToNext));
        }
        
        return result;
    }
    
    /// <summary>
    /// Clears all caches (neighbors and paths).
    /// </summary>
    public void ClearCache()
    {
        _neighborCache.Clear();
        _pathCache.Clear();
    }
}

/// <summary>
/// Information about a node in a phonetic path.
/// </summary>
public record PathNode(string Word, string Ipa, float DistanceToNext);
