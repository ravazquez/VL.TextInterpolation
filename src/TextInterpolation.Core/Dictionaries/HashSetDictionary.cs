using System.Collections.Frozen;

namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Simple in-memory dictionary backed by a frozen set for optimal lookup performance.
/// Use this as the base for most dictionary implementations.
/// </summary>
public class HashSetDictionary : IWordDictionary
{
    private readonly FrozenSet<string> _words;
    private readonly Dictionary<int, List<string>> _byLength;

    public HashSetDictionary(
        IEnumerable<string> words, 
        string name = "Custom Dictionary",
        string? language = null, 
        string? region = null)
    {
        Name = name;
        Language = language;
        Region = region;

        // Freeze the set for optimal read performance
        _words = words.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        
        // Build length index for word ladder optimization
        _byLength = _words
            .GroupBy(w => w.Length)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    public string Name { get; }
    public string? Language { get; }
    public string? Region { get; }
    public int Count => _words.Count;
    public IEnumerable<string> Words => _words;

    public bool Contains(string word)
    {
        return _words.Contains(word);
    }

    public IEnumerable<string> GetNeighbors(string word, int maxEditDistance = 1)
    {
        if (string.IsNullOrEmpty(word))
            yield break;

        // For edit distance 1, only need to check words of length ±1
        var minLen = Math.Max(1, word.Length - maxEditDistance);
        var maxLen = word.Length + maxEditDistance;

        for (int len = minLen; len <= maxLen; len++)
        {
            if (!_byLength.TryGetValue(len, out var candidates))
                continue;

            foreach (var candidate in candidates)
            {
                if (candidate.Equals(word, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (EditDistance(word, candidate) <= maxEditDistance)
                {
                    yield return candidate;
                }
            }
        }
    }

    public IEnumerable<string> GetByPrefix(string prefix, int maxResults = 100)
    {
        if (string.IsNullOrEmpty(prefix))
            yield break;

        int count = 0;
        foreach (var word in _words)
        {
            if (word.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                yield return word;
                if (++count >= maxResults)
                    yield break;
            }
        }
    }

    public IEnumerable<string> GetByLength(int length)
    {
        if (_byLength.TryGetValue(length, out var words))
        {
            return words;
        }
        return Enumerable.Empty<string>();
    }

    /// <summary>
    /// Compute Levenshtein edit distance between two strings.
    /// Optimized for early exit when exceeding maxDistance.
    /// </summary>
    private static int EditDistance(string a, string b, int maxDistance = int.MaxValue)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;
        if (Math.Abs(a.Length - b.Length) > maxDistance) return maxDistance + 1;

        // Use only two rows instead of full matrix
        var prevRow = new int[b.Length + 1];
        var currRow = new int[b.Length + 1];

        for (int j = 0; j <= b.Length; j++)
            prevRow[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            currRow[0] = i;
            int minInRow = i;

            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                currRow[j] = Math.Min(
                    Math.Min(currRow[j - 1] + 1, prevRow[j] + 1),
                    prevRow[j - 1] + cost);
                
                minInRow = Math.Min(minInRow, currRow[j]);
            }

            // Early exit if minimum in row exceeds max distance
            if (minInRow > maxDistance)
                return maxDistance + 1;

            // Swap rows
            (prevRow, currRow) = (currRow, prevRow);
        }

        return prevRow[b.Length];
    }
}
