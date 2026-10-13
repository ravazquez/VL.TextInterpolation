using System.Collections.Concurrent;
using VL.TextInterpolation.Semantic;

namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// The sound-space data: every READING — a (spelling, language, pronunciation) — of the
/// loaded files, with a bigram index for "which words sound like this one?" queries. A
/// spelling shared by several languages (en <i>pain</i> /peɪn/, fr <i>pain</i> /pɛ̃/) keeps
/// every reading; nothing resolves across languages and file order means nothing (readings
/// are held in one canonical order). Scoring, proposing and charting all read the same
/// readings, so they always agree. Pathfinding belongs to the Navigator.
/// </summary>
internal sealed class PhoneticGraph
{
    private readonly string[] _words;            // per reading, canonical order
    private readonly string[] _languages;
    private readonly string[] _ipas;
    private readonly PhoneticVector[] _vectors;  // per reading: the neighbour pre-filter
    private readonly Dictionary<string, int[]> _readingsOf; // spelling → its readings
    private readonly Dictionary<string, List<int>> _bigramIndex = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, List<Neighbor>> _neighborCache = new(StringComparer.OrdinalIgnoreCase);
    private float[][]? _coordinates; // the chart, built lazily on first Gradient use

    public PhoneticGraph(IEnumerable<(string Word, string Ipa, string Language)> readings)
    {
        var list = readings.ToList();
        list.Sort((a, b) =>
        {
            int c = StringComparer.OrdinalIgnoreCase.Compare(a.Word, b.Word);
            if (c == 0) c = string.CompareOrdinal(a.Language, b.Language);
            if (c == 0) c = string.CompareOrdinal(a.Word, b.Word);
            return c;
        });

        int n = list.Count;
        _words = new string[n];
        _languages = new string[n];
        _ipas = new string[n];
        var rows = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < n; i++)
        {
            var (word, ipa, language) = list[i];
            if (i > 0 &&
                StringComparer.OrdinalIgnoreCase.Equals(list[i - 1].Word, word) &&
                string.Equals(list[i - 1].Language, language, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(
                    $"'{word}' ({language}) has more than one pronunciation in the loaded files — load each language once.");

            _words[i] = word;
            _languages[i] = language;
            _ipas[i] = ipa;
            if (!rows.TryGetValue(word, out var r)) rows[word] = r = new List<int>(1);
            r.Add(i);
        }
        _readingsOf = rows.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray(), StringComparer.OrdinalIgnoreCase);

        _vectors = new PhoneticVector[n];
        Parallel.For(0, n, i => _vectors[i] = new PhoneticVector(_ipas[i]));

        for (int i = 0; i < n; i++)
            foreach (var bigram in GetBigrams(_ipas[i]))
            {
                if (!_bigramIndex.TryGetValue(bigram, out var list2))
                    _bigramIndex[bigram] = list2 = new List<int>();
                list2.Add(i);
            }
    }

    /// <summary>One entry per reading (a shared spelling appears once per language), index-aligned with <see cref="CoordinateAt"/>.</summary>
    public IReadOnlyList<string> Words => _words;

    /// <summary>The languages this spelling has readings in — the full set; empty if not loaded.</summary>
    public IReadOnlyList<string> LanguagesOf(string word)
        => _readingsOf.TryGetValue(word ?? string.Empty, out var rows)
            ? rows.Select(r => _languages[r]).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            : Array.Empty<string>();

    /// <summary>
    /// The pronunciations a word is scored with: every reading the data has; for a word the
    /// data lacks, the fallback transcription — so distance, proposals and the chart are
    /// total, and all three use the same pronunciations.
    /// </summary>
    private IReadOnlyList<string> PronunciationsOf(string word)
        => _readingsOf.TryGetValue(word, out var rows)
            ? rows.Select(r => _ipas[r]).ToArray()
            : new[] { FallbackTranscription.Transcribe(word) };

    /// <summary>
    /// Phonetic distance (0 = same sound, 1 = far). A spelling with several readings is as
    /// close as its closest reading — the journey engages whichever pronunciation fits.
    /// </summary>
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        float best = float.PositiveInfinity;
        foreach (var ia in PronunciationsOf(a))
            foreach (var ib in PronunciationsOf(b))
                best = Math.Min(best, PhoneticDistance.Calculate(ia, ib));
        return best;
    }

    // ── The chart (docs/DESIGN.md §2): sequence-aware feature-bigram coordinates per reading ──

    /// <summary>The coordinate of reading <paramref name="index"/> (see <see cref="PhoneticCoordinate"/>).</summary>
    public float[] CoordinateAt(int index) => Coordinates[index];

    /// <summary>One coordinate per reading; a word the data lacks is charted by its fallback transcription (the chart is total).</summary>
    public IReadOnlyList<float[]> CoordinatesOf(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return Array.Empty<float[]>();
        if (_readingsOf.TryGetValue(word, out var rows)) return rows.Select(r => Coordinates[r]).ToArray();
        return new[] { PhoneticCoordinate.Of(FallbackTranscription.Transcribe(word)) };
    }

    private float[][] Coordinates
    {
        get
        {
            if (_coordinates is { } ready) return ready;
            var built = new float[_ipas.Length][];
            Parallel.For(0, _ipas.Length, i => built[i] = PhoneticCoordinate.Of(_ipas[i]));
            return _coordinates ??= built; // benign race: identical content, one array wins
        }
    }

    /// <summary>
    /// Words that sound like <paramref name="word"/>: bigram candidates per reading, a vector
    /// pre-filter, then the exact phonetic distance. One result per spelling (a homograph is
    /// never proposed twice), scored by its best-matching reading; ties keep canonical order.
    /// </summary>
    public List<Neighbor> FindNeighbors(string word, int maxCount = 50, float maxDistance = 0.5f)
    {
        var cacheKey = $"{word}:{maxCount}:{maxDistance:F2}";
        if (_neighborCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var best = new Dictionary<string, (float Distance, int Row)>(StringComparer.OrdinalIgnoreCase);
        foreach (var sourceIpa in PronunciationsOf(word))
        {
            var sourceVector = new PhoneticVector(sourceIpa);
            int sourceLen = sourceIpa.Length;

            // 1. Bigram candidates with a length filter.
            var candidates = new HashSet<int>();
            const int MaxCandidatesPerBigram = 3000;
            const int MaxTotalCandidates = 1500;
            foreach (var bigram in GetBigrams(sourceIpa))
            {
                if (bigram.Length < 2) continue;
                if (_bigramIndex.TryGetValue(bigram, out var rows))
                {
                    int added = 0;
                    foreach (int row in rows)
                    {
                        if (_words[row].Equals(word, StringComparison.OrdinalIgnoreCase)) continue;
                        if (Math.Abs(_ipas[row].Length - sourceLen) > sourceLen * 0.5 + 3) continue;
                        candidates.Add(row);
                        if (++added >= MaxCandidatesPerBigram) break;
                    }
                }
                if (candidates.Count >= MaxTotalCandidates) break;
            }

            // 2. Vector pre-filter (generous: 3× the final threshold), 3. exact distance.
            float vectorThresholdSq = (maxDistance * 3f) * (maxDistance * 3f);
            foreach (int row in candidates)
            {
                if (PhoneticVector.DistanceSquared(in sourceVector, in _vectors[row]) > vectorThresholdSq) continue;
                float distance = PhoneticDistance.Calculate(sourceIpa, _ipas[row]);
                if (distance > maxDistance) continue;

                var spelling = _words[row];
                if (!best.TryGetValue(spelling, out var current) || distance < current.Distance ||
                    (distance == current.Distance && row < current.Row))
                    best[spelling] = (distance, row);
            }
        }

        var result = best
            .OrderBy(kv => kv.Value.Distance)
            .ThenBy(kv => kv.Value.Row)
            .Take(maxCount)
            .Select(kv => new Neighbor(_words[kv.Value.Row], kv.Value.Distance))
            .ToList();

        _neighborCache[cacheKey] = result;
        return result;
    }

    private static HashSet<string> GetBigrams(string ipa)
    {
        var bigrams = new HashSet<string>();
        var normalized = ipa.Replace("ˈ", "").Replace("ˌ", "").Replace("ː", "").Replace(".", "");
        for (int i = 0; i < normalized.Length - 1; i++)
            bigrams.Add(normalized.Substring(i, 2));
        foreach (char c in normalized)
            bigrams.Add(c.ToString());
        return bigrams;
    }
}
