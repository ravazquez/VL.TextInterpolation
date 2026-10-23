using System.Collections.Concurrent;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The neighbor lookup behind the spelling and appearance spaces: which vocabulary words lie
/// within two character edits of a word. Two is all a walk ever uses: it prefers one-letter
/// steps, which cost less, and changes two only where no one-letter step leads on (light →
/// flight → flirt → dirt → dark, not light → aright → dark); three or more found the same walks
/// at every pace. Built once per space — words bucketed by length, plus a
/// 1–3-letter n-gram index that pre-filters candidates — and answers are cached per word.
/// Results follow vocabulary order, so they are deterministic run to run.
/// </summary>
internal sealed class VocabularyIndex
{
    private readonly Dictionary<int, List<string>> _byLength = new();
    private readonly Dictionary<string, HashSet<string>> _byNgram = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string[]> _cache = new(StringComparer.OrdinalIgnoreCase);
    private const int MaxEditDistance = 2;

    public VocabularyIndex(IEnumerable<string> vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in vocabulary)
        {
            var word = raw?.Trim();
            if (string.IsNullOrEmpty(word) || !seen.Add(word)) continue;

            if (!_byLength.TryGetValue(word.Length, out var bucket))
                _byLength[word.Length] = bucket = new List<string>();
            bucket.Add(word);

            var lower = word.ToLowerInvariant();
            for (int len = 1; len <= 3; len++)
                for (int i = 0; i + len <= lower.Length; i++)
                {
                    var gram = lower.Substring(i, len);
                    if (!_byNgram.TryGetValue(gram, out var set))
                        _byNgram[gram] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    set.Add(word);
                }
        }
    }

    /// <summary>Vocabulary words within the index's edit distance of <paramref name="word"/> (excluding itself).</summary>
    public IReadOnlyList<string> Neighbors(string word) => _cache.GetOrAdd(word ?? string.Empty, Find);

    private string[] Find(string word)
    {
        if (word.Length == 0) return Array.Empty<string>();

        int minLen = Math.Max(1, word.Length - MaxEditDistance);
        int maxLen = word.Length + MaxEditDistance;

        // Pre-filter: candidates sharing an n-gram with the word (cheap; exact check follows).
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lower = word.ToLowerInvariant();
        for (int len = 1; len <= Math.Min(3, lower.Length); len++)
            for (int i = 0; i + len <= lower.Length; i++)
                if (_byNgram.TryGetValue(lower.Substring(i, len), out var matches))
                    foreach (var match in matches)
                        if (match.Length >= minLen && match.Length <= maxLen)
                            candidates.Add(match);

        var result = new List<string>();
        for (int len = minLen; len <= maxLen; len++)
        {
            if (!_byLength.TryGetValue(len, out var bucket)) continue;
            foreach (var candidate in bucket)
            {
                if (candidate.Equals(word, StringComparison.OrdinalIgnoreCase)) continue;
                if (!candidates.Contains(candidate)) continue;
                if (BoundedEditDistance(word, candidate, MaxEditDistance) <= MaxEditDistance)
                    result.Add(candidate);
            }
        }
        return result.ToArray();
    }

    // Case-insensitive Levenshtein that stops early once every cell in a row exceeds the bound.
    private static int BoundedEditDistance(string a, string b, int bound)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;
        if (Math.Abs(a.Length - b.Length) > bound) return bound + 1;

        var prev = new int[b.Length + 1];
        var curr = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            curr[0] = i;
            int rowMin = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
                rowMin = Math.Min(rowMin, curr[j]);
            }
            if (rowMin > bound) return bound + 1;
            (prev, curr) = (curr, prev);
        }
        return prev[b.Length];
    }
}
