using VL.TextInterpolation.Semantic;
using System.Runtime.CompilerServices;

namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// The sound-space data backend: a bigram-indexed neighbour lookup over IPA transcriptions.
///
/// <para>
/// Treats all words in the IPA database as points in phonetic space and answers
/// "which words sound similar to this one?" queries. Pathfinding between words
/// belongs to the Navigator (see Navigation/Navigator.cs).
/// </para>
///
/// <para>
/// Performance: Uses pre-computed PhoneticVectors for O(1) distance calculations
/// instead of O(n*m) Levenshtein-based distance. This enables real-time lookups.
/// </para>
/// </summary>
internal class PhoneticGraph
{
    private readonly Dictionary<string, string> _wordToIpa;
    private readonly Dictionary<string, List<string>> _bigramIndex; // a word adds each bigram once, so no dupes
    private readonly Dictionary<string, string> _ipaToWord; // Reverse lookup

    // Pre-computed vectors for O(1) distance
    private readonly string[] _wordList;           // Index -> word
    private readonly PhoneticVector[] _vectors;    // Index -> pre-computed vector
    private readonly Dictionary<string, int> _wordToIndex; // word -> index

    // Cache for computed neighbors. Concurrent: the graph is a process-wide singleton and
    // several TextLerp plans may run FindNeighbors at once (planning can be async).
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<Neighbor>> _neighborCache;

    /// <summary>
    /// Creates a new phonetic graph from the IPA database.
    /// Pre-computes phonetic vectors for fast distance calculation.
    /// </summary>
    public PhoneticGraph(Dictionary<string, string> wordToIpa)
    {
        _wordToIpa = new Dictionary<string, string>(wordToIpa, StringComparer.OrdinalIgnoreCase);
        _bigramIndex = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        _ipaToWord = new Dictionary<string, string>(StringComparer.Ordinal);
        _neighborCache = new System.Collections.Concurrent.ConcurrentDictionary<string, List<Neighbor>>(StringComparer.OrdinalIgnoreCase);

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

    // ── The chart (docs/DESIGN.md §2): weight-scaled feature coordinates per word ──

    private float[][]? _coordinates; // built lazily on first Gradient use; ~64B/word

    /// <summary>All words, index-aligned with <see cref="CoordinateAt"/>.</summary>
    public IReadOnlyList<string> Words => _wordList;

    /// <summary>The coordinate of word <paramref name="index"/> (see <see cref="PhoneticVector.ToCoordinate"/>).</summary>
    public float[] CoordinateAt(int index) => Coordinates[index];

    /// <summary>
    /// The coordinate for any word: its precomputed vector when the data covers it, else one
    /// computed from the same transcription <see cref="Distance"/> would use — the phonetic
    /// chart is total, so Gradient travel works even for endpoints outside the data.
    /// </summary>
    public float[]? CoordinateOf(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return null;
        if (_wordToIndex.TryGetValue(word, out var index)) return Coordinates[index];
        return new PhoneticVector(TranscriptionOf(word)).ToCoordinate();
    }

    private float[][] Coordinates
    {
        get
        {
            if (_coordinates is { } ready) return ready;
            var built = new float[_vectors.Length][];
            Parallel.For(0, _vectors.Length, i => built[i] = _vectors[i].ToCoordinate());
            return _coordinates ??= built; // benign race: identical content, one array wins
        }
    }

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
    /// The IPA transcription this graph uses for a word: its own data when covered,
    /// the shared fallback (verified table, then letter-to-sound rules) otherwise.
    /// The single transcription authority — scoring and proposing always agree.
    /// </summary>
    public string TranscriptionOf(string word)
    {
        if (_wordToIpa.TryGetValue(word, out var ipa))
            return ipa;
        return FallbackTranscription.Transcribe(word);
    }

    /// <summary>
    /// Phonetic distance between two words (0 = same sound, 1 = far), scored on this
    /// graph's own transcriptions so it is coherent with <see cref="FindNeighbors"/>.
    /// </summary>
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        return PhoneticDistance.Calculate(TranscriptionOf(a), TranscriptionOf(b));
    }

    /// <summary>
    /// Gets the pre-computed vector for a word, or computes one on-the-fly.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private PhoneticVector GetVector(string word)
    {
        if (_wordToIndex.TryGetValue(word, out var index))
            return _vectors[index];
        return new PhoneticVector(TranscriptionOf(word));
    }

    /// <summary>
    /// Gets the IPA for a word, transcribing if necessary.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string GetIpa(string word) => TranscriptionOf(word);

    /// <summary>
    /// Finds phonetically similar words (neighbors in the graph).
    /// Two-stage approach: vector distance for fast pre-filtering, then accurate PhoneticDistance.
    /// </summary>
    public List<Neighbor> FindNeighbors(string word, int maxCount = 50, float maxDistance = 0.5f)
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
        var neighbors = new List<Neighbor>();

        foreach (var (candidate, idx) in vectorFiltered)
        {
            if (!_wordToIpa.TryGetValue(candidate, out var candidateIpa))
                continue;

            // Use REAL phonetic distance for accuracy
            var distance = PhoneticDistance.Calculate(sourceIpa, candidateIpa);

            if (distance <= maxDistance)
            {
                neighbors.Add(new Neighbor(candidate, distance));
            }
        }

        // Sort by distance and limit
        var result = neighbors
            .OrderBy(n => n.Distance)
            .Take(maxCount)
            .ToList();

        _neighborCache[cacheKey] = result;
        return result;
    }

    /// <summary>
    /// Clears the neighbor cache.
    /// </summary>
    public void ClearCache()
    {
        _neighborCache.Clear();
    }
}
