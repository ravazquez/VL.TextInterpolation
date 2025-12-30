using VL.TextInterpolation.Phonetics;

namespace VL.TextInterpolation;

/// <summary>
/// Bridges the gap between CognateClusters (vocabulary source) and the phonetic system.
/// Instead of maintaining separate phonetic clusters, this dynamically reorders
/// cognate clusters based on phonetic similarity.
/// 
/// <para>
/// This provides the best of both worlds:
/// - Vocabulary from a single source (CognateClusters)
/// - Optimal ordering computed on-demand using phonetic distance
/// - No duplicate maintenance needed
/// </para>
/// </summary>
public class PhoneticClusterReorderer
{
    private readonly PhoneticPathFinder _pathFinder;
    private readonly IpaTranscriber _transcriber;
    
    // Cache reordered paths for performance
    private readonly Dictionary<(string, string), string[]> _pathCache = new();
    
    public static PhoneticClusterReorderer Instance { get; } = new();
    
    public PhoneticClusterReorderer()
    {
        _transcriber = new IpaTranscriber();
        _pathFinder = new PhoneticPathFinder(_transcriber);
    }
    
    /// <summary>
    /// Adds custom IPA transcriptions to improve accuracy.
    /// </summary>
    public void AddIpaData(IReadOnlyDictionary<string, string> data)
    {
        _transcriber.AddIpaData(data);
        _pathCache.Clear(); // Invalidate cache
    }
    
    /// <summary>
    /// Loads IPA data from a TSV file.
    /// Format: word[TAB]ipa[TAB]language (language optional)
    /// </summary>
    public void LoadTsvFile(string filePath)
    {
        _transcriber.LoadTsvFile(filePath);
        _pathCache.Clear();
    }
    
    /// <summary>
    /// Loads the CMU Pronouncing Dictionary (134,000+ English words).
    /// Download from: https://github.com/cmusphinx/cmudict
    /// </summary>
    public void LoadCmuDict(string filePath)
    {
        _transcriber.LoadCmuDict(filePath);
        _pathCache.Clear();
    }
    
    /// <summary>
    /// Downloads and loads the CMU dictionary from GitHub.
    /// Provides accurate IPA for 134,000+ English words.
    /// </summary>
    public async Task LoadCmuDictFromWebAsync(
        HttpClient? httpClient = null,
        CancellationToken cancellationToken = default)
    {
        await _transcriber.LoadCmuDictFromWebAsync(httpClient, cancellationToken);
        _pathCache.Clear();
    }
    
    /// <summary>
    /// Gets the number of words with IPA transcriptions in the database.
    /// </summary>
    public int IpaDatabaseCount => _transcriber.DatabaseCount;
    
    /// <summary>
    /// Gets IPA transcription for a word.
    /// </summary>
    public string GetIpa(string word) => _transcriber.Transcribe(word);
    
    /// <summary>
    /// Builds a morphing path from source to target, dynamically reordered by phonetic similarity.
    /// Uses CognateClusters as the vocabulary source.
    /// </summary>
    public string[]? BuildPhoneticPath(string from, string to)
    {
        var key = (from.ToLowerInvariant(), to.ToLowerInvariant());
        
        if (_pathCache.TryGetValue(key, out var cached))
            return cached;
        
        // First, get the cognate cluster that contains both words
        var cognatePath = CognateClusters.BuildMorphingPath(from, to);
        
        if (cognatePath == null || cognatePath.Length < 2)
        {
            // No cognate path exists - can't help phonetically
            return null;
        }
        
        // If path is short, no reordering needed
        if (cognatePath.Length <= 2)
        {
            _pathCache[key] = cognatePath;
            return cognatePath;
        }
        
        // Get unique words from the cluster (cognate paths may have duplicates for dwell time)
        var uniqueWords = cognatePath.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        
        // Find source and target in the list
        string? actualSource = uniqueWords.FirstOrDefault(w => w.Equals(from, StringComparison.OrdinalIgnoreCase));
        string? actualTarget = uniqueWords.FirstOrDefault(w => w.Equals(to, StringComparison.OrdinalIgnoreCase));
        
        if (actualSource == null || actualTarget == null)
        {
            _pathCache[key] = cognatePath;
            return cognatePath;
        }
        
        // For small clusters, use exhaustive search for optimal path
        // For larger clusters, use greedy heuristic
        List<string> reordered;
        if (uniqueWords.Count <= 8)
        {
            reordered = FindOptimalPathExhaustive(uniqueWords, actualSource, actualTarget);
        }
        else
        {
            reordered = _pathFinder.ReorderCluster(uniqueWords, actualSource, actualTarget);
            
            // Make sure source is first and target is last
            if (!reordered[0].Equals(actualSource, StringComparison.OrdinalIgnoreCase))
            {
                reordered.Remove(actualSource);
                reordered.Insert(0, actualSource);
            }
            if (!reordered[^1].Equals(actualTarget, StringComparison.OrdinalIgnoreCase))
            {
                reordered.Remove(actualTarget);
                reordered.Add(actualTarget);
            }
        }
        
        var result = reordered.ToArray();
        _pathCache[key] = result;
        return result;
    }
    
    /// <summary>
    /// Finds the optimal path through all words using exhaustive search.
    /// Only practical for small clusters (≤8 words).
    /// </summary>
    private List<string> FindOptimalPathExhaustive(List<string> words, string source, string target)
    {
        // Get words that are neither source nor target
        var middleWords = words
            .Where(w => !w.Equals(source, StringComparison.OrdinalIgnoreCase) 
                     && !w.Equals(target, StringComparison.OrdinalIgnoreCase))
            .ToList();
        
        if (middleWords.Count == 0)
        {
            return new List<string> { source, target };
        }
        
        // Pre-compute IPA for all words
        var ipaCache = words.ToDictionary(
            w => w, 
            w => _transcriber.Transcribe(w), 
            StringComparer.OrdinalIgnoreCase);
        
        float bestDistance = float.MaxValue;
        List<string>? bestPath = null;
        
        // Try all permutations of middle words
        foreach (var perm in GetPermutations(middleWords))
        {
            var path = new List<string> { source };
            path.AddRange(perm);
            path.Add(target);
            
            float totalDist = 0;
            for (int i = 0; i < path.Count - 1; i++)
            {
                totalDist += PhoneticDistance.Calculate(ipaCache[path[i]], ipaCache[path[i + 1]]);
                
                // Early exit if already worse than best
                if (totalDist >= bestDistance)
                    break;
            }
            
            if (totalDist < bestDistance)
            {
                bestDistance = totalDist;
                bestPath = path;
            }
        }
        
        return bestPath ?? new List<string> { source, target };
    }
    
    /// <summary>
    /// Generates all permutations of a list.
    /// </summary>
    private static IEnumerable<List<string>> GetPermutations(List<string> list)
    {
        if (list.Count <= 1)
        {
            yield return list.ToList();
            yield break;
        }
        
        foreach (var item in list)
        {
            var remaining = list.Where(x => x != item).ToList();
            foreach (var perm in GetPermutations(remaining))
            {
                var result = new List<string> { item };
                result.AddRange(perm);
                yield return result;
            }
        }
    }
    
    /// <summary>
    /// Analyzes a path and returns detailed phonetic information for debugging.
    /// </summary>
    public List<PathStepInfo> AnalyzePath(string[] path)
    {
        var result = new List<PathStepInfo>();
        
        for (int i = 0; i < path.Length; i++)
        {
            string word = path[i];
            string ipa = _transcriber.Transcribe(word);
            string? language = CognateClusters.GetLanguage(word);
            float distToNext = 0;
            
            if (i < path.Length - 1)
            {
                string nextIpa = _transcriber.Transcribe(path[i + 1]);
                distToNext = PhoneticDistance.Calculate(ipa, nextIpa);
            }
            
            result.Add(new PathStepInfo(word, ipa, language, distToNext));
        }
        
        return result;
    }
    
    /// <summary>
    /// Compares orthographic vs phonetic ordering of a cluster.
    /// </summary>
    public PathComparison CompareOrdering(string from, string to)
    {
        var orthographic = CognateClusters.BuildMorphingPath(from, to) ?? Array.Empty<string>();
        var phonetic = BuildPhoneticPath(from, to) ?? Array.Empty<string>();
        
        float orthoDistance = CalculateTotalDistance(orthographic);
        float phoneticDistance = CalculateTotalDistance(phonetic);
        
        return new PathComparison(
            OrthographicPath: orthographic,
            PhoneticPath: phonetic,
            OrthographicPhoneticDistance: orthoDistance,
            PhoneticPhoneticDistance: phoneticDistance,
            Improvement: orthoDistance > 0 ? (orthoDistance - phoneticDistance) / orthoDistance : 0
        );
    }
    
    private float CalculateTotalDistance(string[] path)
    {
        return _pathFinder.TotalPathDistance(path);
    }
    
    /// <summary>
    /// Clears the path cache (call after adding new IPA data).
    /// </summary>
    public void ClearCache() => _pathCache.Clear();
}

/// <summary>
/// Information about a single step in a phonetic path.
/// </summary>
public record PathStepInfo(
    string Word,
    string Ipa,
    string? Language,
    float DistanceToNext
);

/// <summary>
/// Comparison between orthographic and phonetic path orderings.
/// </summary>
public record PathComparison(
    string[] OrthographicPath,
    string[] PhoneticPath,
    float OrthographicPhoneticDistance,
    float PhoneticPhoneticDistance,
    float Improvement
);
