using System.Buffers;
using System.Collections.Concurrent;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The neighbor lookup behind the spelling and appearance spaces: which vocabulary words lie
/// within two character edits of a word. Two is all a walk ever uses: it prefers one-letter
/// steps, which cost less, and changes two only where no one-letter step leads on (light →
/// flight → flirt → dirt → dark, not light → aright → dark); three or more found the same walks
/// at every pace. Built once per space — words bucketed by length, plus an index of which words
/// hold which pair of neighboring letters — and answers are cached per word, nearest first by
/// the space's own distance (equally near ones shortest first, then in vocabulary order, so they
/// are deterministic run to run).
/// </summary>
internal sealed class VocabularyIndex
{
    private readonly List<string> _words = new();                       // vocabulary order
    private readonly Dictionary<int, List<int>> _byLength = new();       // length → its words
    private readonly Dictionary<int, (int Word, int Count)[]> _withPair; // pair of letters → the words holding it, how often
    private readonly ConcurrentDictionary<string, string[]> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<string, string, float> _distance;
    private const int MaxEditDistance = 2;

    /// <param name="vocabulary">The words.</param>
    /// <param name="distance">The space's own distance, which orders each word's neighbors.</param>
    public VocabularyIndex(IEnumerable<string> vocabulary, Func<string, string, float> distance)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);
        _distance = distance;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var withPair = new Dictionary<int, List<(int, int)>>();
        foreach (var raw in vocabulary)
        {
            var word = raw?.Trim();
            if (string.IsNullOrEmpty(word) || !seen.Add(word)) continue;

            int id = _words.Count;
            _words.Add(word);
            if (!_byLength.TryGetValue(word.Length, out var bucket))
                _byLength[word.Length] = bucket = new List<int>();
            bucket.Add(id);

            foreach (var (pair, count) in PairsOf(word))
            {
                if (!withPair.TryGetValue(pair, out var holders))
                    withPair[pair] = holders = new List<(int, int)>();
                holders.Add((id, count));
            }
        }
        _withPair = withPair.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
    }

    /// <summary>Vocabulary words within the index's edit distance of <paramref name="word"/> (excluding itself), nearest first.</summary>
    public IReadOnlyList<string> Neighbors(string word) => _cache.GetOrAdd(word ?? string.Empty, Find);

    private string[] Find(string word)
    {
        if (word.Length == 0) return Array.Empty<string>();

        int minLen = Math.Max(1, word.Length - MaxEditDistance);
        int maxLen = word.Length + MaxEditDistance;

        // How many pairs of neighboring letters (the word's edges included) each word shares with
        // this one. One edit breaks at most two pairs, so a word two edits away still shares all
        // but four of the longer word's: only those are checked letter by letter.
        var shared = ArrayPool<int>.Shared.Rent(_words.Count);
        Array.Clear(shared, 0, _words.Count);
        var touched = new List<int>();
        var found = new List<int>();
        try
        {
            foreach (var (pair, count) in PairsOf(word))
                if (_withPair.TryGetValue(pair, out var holders))
                    foreach (var (holder, held) in holders)
                    {
                        if (shared[holder] == 0) touched.Add(holder);
                        shared[holder] += Math.Min(count, held);
                    }

            foreach (int id in touched)
            {
                var candidate = _words[id];
                if (candidate.Length < minLen || candidate.Length > maxLen) continue;
                if (shared[id] >= Math.Max(word.Length, candidate.Length) + 1 - 2 * MaxEditDistance && Within(word, candidate))
                    found.Add(id);
            }

            // Short words can be two edits apart sharing no pair, only a letter (cat, oak). Sharing
            // no letter either, they have nothing in common (in, аж): no neighbors.
            for (int len = minLen; len <= maxLen; len++)
            {
                if (Math.Max(word.Length, len) + 1 - 2 * MaxEditDistance > 0) continue;
                if (!_byLength.TryGetValue(len, out var bucket)) continue;
                foreach (int id in bucket)
                    if (shared[id] == 0 && SharesALetter(word, _words[id]) && Within(word, _words[id]))
                        found.Add(id);
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(shared);
        }

        found.Sort((a, b) =>
        {
            int c = _words[a].Length.CompareTo(_words[b].Length);
            return c != 0 ? c : a.CompareTo(b);
        });
        return found.Select(id => _words[id]).OrderBy(neighbor => _distance(word, neighbor)).ToArray();
    }

    private static bool SharesALetter(string a, string b)
    {
        foreach (char x in a)
            foreach (char y in b)
                if (char.ToLowerInvariant(x) == char.ToLowerInvariant(y)) return true;
        return false;
    }

    // Within the index's edit distance, and not the word itself.
    private static bool Within(string word, string candidate)
        => !candidate.Equals(word, StringComparison.OrdinalIgnoreCase) &&
           BoundedEditDistance(word, candidate, MaxEditDistance) <= MaxEditDistance;

    // The word's pairs of neighboring letters, case folded, with its first and last letter each
    // paired with the word's edge; how often each occurs.
    private static Dictionary<int, int> PairsOf(string word)
    {
        var pairs = new Dictionary<int, int>();
        char previous = '\0';
        for (int i = 0; i <= word.Length; i++)
        {
            char current = i < word.Length ? char.ToLowerInvariant(word[i]) : '\0';
            int pair = (previous << 16) | current;
            pairs[pair] = pairs.GetValueOrDefault(pair) + 1;
            previous = current;
        }
        return pairs;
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
