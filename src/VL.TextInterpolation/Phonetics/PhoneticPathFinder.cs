namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Finds optimal phonetic paths through cognate clusters.
/// 
/// <para>
/// Given a source and target word in a cluster, this finds the order of intermediate
/// words that minimizes total phonetic distance. This is essentially a shortest path
/// problem through a weighted graph where edge weights are phonetic distances.
/// </para>
/// </summary>
public class PhoneticPathFinder
{
    private readonly IpaTranscriber _transcriber;
    
    public PhoneticPathFinder(IpaTranscriber? transcriber = null)
    {
        _transcriber = transcriber ?? new IpaTranscriber();
    }
    
    /// <summary>
    /// Find the optimal path through a set of words from source to target,
    /// minimizing total phonetic distance.
    /// </summary>
    /// <param name="words">All words in the cluster</param>
    /// <param name="source">Starting word</param>
    /// <param name="target">Ending word</param>
    /// <returns>Ordered list of words from source to target</returns>
    public List<string> FindOptimalPath(IEnumerable<string> words, string source, string target)
    {
        var wordList = words.ToList();
        
        // Handle edge cases
        if (wordList.Count == 0)
            return new List<string>();
        if (wordList.Count == 1)
            return wordList;
        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
            return new List<string> { source };
        
        // Get IPA for all words
        var wordToIpa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in wordList)
        {
            wordToIpa[word] = _transcriber.Transcribe(word);
        }
        
        // Build distance matrix
        var distances = new Dictionary<(string, string), float>();
        foreach (var w1 in wordList)
        {
            foreach (var w2 in wordList)
            {
                if (!string.Equals(w1, w2, StringComparison.OrdinalIgnoreCase))
                {
                    float dist = PhoneticDistance.Calculate(wordToIpa[w1], wordToIpa[w2]);
                    distances[(w1, w2)] = dist;
                    distances[(w2, w1)] = dist; // Symmetric
                }
            }
        }
        
        // Find source and target in word list
        string? actualSource = wordList.FirstOrDefault(w => w.Equals(source, StringComparison.OrdinalIgnoreCase));
        string? actualTarget = wordList.FirstOrDefault(w => w.Equals(target, StringComparison.OrdinalIgnoreCase));
        
        if (actualSource == null || actualTarget == null)
        {
            // Source or target not in cluster, return original order
            return wordList;
        }
        
        // Use Dijkstra's algorithm to find shortest path
        return Dijkstra(wordList, actualSource, actualTarget, distances);
    }
    
    /// <summary>
    /// Reorder a cluster to minimize total phonetic distance while visiting all words.
    /// This finds a good (but not necessarily optimal) Hamiltonian path.
    /// </summary>
    /// <param name="words">Words to reorder</param>
    /// <param name="startWord">Optional starting word</param>
    /// <param name="endWord">Optional ending word</param>
    /// <returns>Reordered list minimizing phonetic jumps</returns>
    public List<string> ReorderCluster(IEnumerable<string> words, string? startWord = null, string? endWord = null)
    {
        var wordList = words.ToList();
        
        if (wordList.Count <= 2)
            return wordList;
        
        // Get IPA for all words
        var wordToIpa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in wordList)
        {
            wordToIpa[word] = _transcriber.Transcribe(word);
        }
        
        // Greedy nearest neighbor heuristic
        var result = new List<string>();
        var remaining = new HashSet<string>(wordList, StringComparer.OrdinalIgnoreCase);
        
        // Start with specified word or find best starting point
        string current;
        if (startWord != null && remaining.Contains(startWord))
        {
            current = remaining.First(w => w.Equals(startWord, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            // Start from a random/first word for now
            // Could optimize by trying all starting points
            current = wordList[0];
        }
        
        result.Add(current);
        remaining.Remove(current);
        
        // Remove end word from consideration until the end
        string? actualEndWord = null;
        if (endWord != null)
        {
            actualEndWord = remaining.FirstOrDefault(w => w.Equals(endWord, StringComparison.OrdinalIgnoreCase));
            if (actualEndWord != null)
                remaining.Remove(actualEndWord);
        }
        
        // Greedily add nearest neighbor
        while (remaining.Count > 0)
        {
            string currentIpa = wordToIpa[current];
            
            string? nearest = null;
            float nearestDist = float.MaxValue;
            
            foreach (var word in remaining)
            {
                float dist = PhoneticDistance.Calculate(currentIpa, wordToIpa[word]);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = word;
                }
            }
            
            if (nearest != null)
            {
                result.Add(nearest);
                remaining.Remove(nearest);
                current = nearest;
            }
            else
            {
                break;
            }
        }
        
        // Add end word at the end
        if (actualEndWord != null)
        {
            result.Add(actualEndWord);
        }
        
        return result;
    }
    
    /// <summary>
    /// Find path from source to target using only words in the cluster.
    /// Uses Dijkstra's algorithm for shortest phonetic path.
    /// </summary>
    private static List<string> Dijkstra(
        List<string> words, 
        string source, 
        string target,
        Dictionary<(string, string), float> distances)
    {
        // Priority queue: (distance, word)
        var queue = new PriorityQueue<string, float>();
        var dist = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        var prev = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var w in words)
        {
            dist[w] = float.MaxValue;
            prev[w] = null;
        }
        
        dist[source] = 0;
        queue.Enqueue(source, 0);
        
        while (queue.Count > 0)
        {
            string u = queue.Dequeue();
            
            if (u.Equals(target, StringComparison.OrdinalIgnoreCase))
                break;
            
            foreach (var v in words)
            {
                if (u.Equals(v, StringComparison.OrdinalIgnoreCase))
                    continue;
                
                if (!distances.TryGetValue((u, v), out float edgeDist))
                    continue;
                
                float alt = dist[u] + edgeDist;
                if (alt < dist[v])
                {
                    dist[v] = alt;
                    prev[v] = u;
                    queue.Enqueue(v, alt);
                }
            }
        }
        
        // Reconstruct path
        var path = new List<string>();
        string? current = target;
        
        while (current != null)
        {
            path.Insert(0, current);
            prev.TryGetValue(current, out current);
        }
        
        return path;
    }
    
    /// <summary>
    /// Get detailed phonetic information for debugging/visualization.
    /// </summary>
    public List<(string Word, string Ipa, float DistanceToNext)> AnalyzePath(IEnumerable<string> path)
    {
        var pathList = path.ToList();
        var result = new List<(string, string, float)>();
        
        for (int i = 0; i < pathList.Count; i++)
        {
            string word = pathList[i];
            string ipa = _transcriber.Transcribe(word);
            float distToNext = 0;
            
            if (i < pathList.Count - 1)
            {
                string nextIpa = _transcriber.Transcribe(pathList[i + 1]);
                distToNext = PhoneticDistance.Calculate(ipa, nextIpa);
            }
            
            result.Add((word, ipa, distToNext));
        }
        
        return result;
    }
    
    /// <summary>
    /// Calculate total path distance for a given word ordering.
    /// </summary>
    public float TotalPathDistance(IEnumerable<string> path)
    {
        var pathList = path.ToList();
        float total = 0;
        
        for (int i = 0; i < pathList.Count - 1; i++)
        {
            string ipa1 = _transcriber.Transcribe(pathList[i]);
            string ipa2 = _transcriber.Transcribe(pathList[i + 1]);
            total += PhoneticDistance.Calculate(ipa1, ipa2);
        }
        
        return total;
    }
}
