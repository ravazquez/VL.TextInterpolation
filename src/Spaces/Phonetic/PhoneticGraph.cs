using System.Buffers;
using System.Collections.Concurrent;
using System.Numerics;
using static VL.TextInterpolation.Spaces.Phonemes;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The sound-space data: every READING — a (spelling, language, pronunciation) — of the
/// loaded files, each split into its phonemes and placed at its coordinates, with an index of
/// which readings share which pair of sounds. A spelling shared by several languages (en
/// <i>pain</i> /peɪn/, fr <i>pain</i> /pɛ̃/) keeps every reading; nothing resolves across
/// languages and file order means nothing (readings are held in one canonical order). Scoring,
/// proposing and coordinates all read the same readings, so they always agree. Pathfinding
/// belongs to the Navigator.
/// </summary>
internal sealed class PhoneticGraph
{
    // How many candidates each of the two ways of finding sound-alikes hands to the exact
    // distance (FindNeighbors): together they hold about 95% of a word's 24 truly nearest.
    private const int CandidatesPerFinder = 400;

    private readonly string[] _words;            // per reading, canonical order
    private readonly string[] _languages;
    private readonly Phoneme[][] _sounds;        // per reading: its phonemes
    private readonly float[][] _coordinates;     // per reading: its coordinates
    private readonly float[][] _axes;            // the directions the coordinates vary most along, orthonormal
    private readonly float[] _onFirstAxes;       // per reading: its coordinates along the first half of those
    private readonly float[] _onLaterAxes;       // … and along the second half (read only for readings still near)
    private readonly Dictionary<string, int[]> _readingsOf; // spelling → its readings
    private readonly Dictionary<string, int> _soundIds = new(StringComparer.Ordinal); // phoneme → id (0 = a word's edge)
    private readonly Dictionary<long, int[]> _readingsWithPair = new(); // pair of sounds → the readings that have it
    private readonly ConcurrentDictionary<string, List<Neighbor>> _neighborCache = new(StringComparer.OrdinalIgnoreCase);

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
        var ipas = new string[n];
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
            ipas[i] = ipa;
            if (!rows.TryGetValue(word, out var r)) rows[word] = r = new List<int>(1);
            r.Add(i);
        }
        _readingsOf = rows.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray(), StringComparer.OrdinalIgnoreCase);

        _sounds = new Phoneme[n][];
        _coordinates = new float[n][];
        Parallel.For(0, n, i =>
        {
            _sounds[i] = Split(ipas[i]);
            _coordinates[i] = PhoneticCoordinate.Of(_sounds[i]);
        });

        _axes = MainAxes(_coordinates, Axes);
        _onFirstAxes = new float[n * Half];
        _onLaterAxes = new float[n * Half];
        Parallel.For(0, n, i =>
        {
            Span<float> onAxes = stackalloc float[Axes];
            Project(_coordinates[i], onAxes);
            onAxes[..Half].CopyTo(_onFirstAxes.AsSpan(i * Half, Half));
            onAxes[Half..].CopyTo(_onLaterAxes.AsSpan(i * Half, Half));
        });

        var withPair = new Dictionary<long, List<int>>();
        for (int i = 0; i < n; i++)
            foreach (var pair in PairsOf(_sounds[i], learn: true))
            {
                if (!withPair.TryGetValue(pair, out var holders)) withPair[pair] = holders = new List<int>();
                holders.Add(i);
            }
        foreach (var (pair, holders) in withPair)
            _readingsWithPair[pair] = holders.ToArray();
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
    /// data lacks, the fallback transcription — so distance, proposals and coordinates are
    /// total, and all three use the same pronunciations.
    /// </summary>
    private IReadOnlyList<Phoneme[]> PronunciationsOf(string word)
        => _readingsOf.TryGetValue(word, out var rows)
            ? rows.Select(r => _sounds[r]).ToArray()
            : new[] { Split(FallbackTranscription.Transcribe(word)) };

    /// <summary>
    /// Phonetic distance (0 = same sound, 1 = far). A spelling with several readings is as
    /// close as its closest reading — the journey engages whichever pronunciation fits.
    /// </summary>
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        float best = float.PositiveInfinity;
        foreach (var sa in PronunciationsOf(a))
            foreach (var sb in PronunciationsOf(b))
                best = Math.Min(best, PhoneticDistance.Between(sa, sb));
        return best;
    }

    // ── The coordinates (docs/DESIGN.md §2): one per reading, see PhoneticCoordinate ──

    /// <summary>The coordinate of reading <paramref name="index"/> (see <see cref="PhoneticCoordinate"/>).</summary>
    public float[] CoordinateAt(int index) => _coordinates[index];

    /// <summary>One coordinate per reading; a word the data lacks gets coordinates from its fallback transcription (every word has coordinates).</summary>
    public IReadOnlyList<float[]> CoordinatesOf(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return Array.Empty<float[]>();
        if (_readingsOf.TryGetValue(word, out var rows)) return rows.Select(r => _coordinates[r]).ToArray();
        return new[] { PhoneticCoordinate.Of(FallbackTranscription.Transcribe(word)) };
    }

    /// <summary>
    /// Words that sound like <paramref name="word"/>. Two ways of finding candidates, which
    /// catch different kinds of sound-alike: the readings sharing the most pairs of sounds with
    /// it (a sound added or dropped: cat → cast), and the readings nearest to it in coordinates
    /// (a sound replaced by a similar one: cat → cad). The exact phonetic distance then ranks
    /// them. One result per spelling (a homograph is never proposed twice), scored by its
    /// best-matching reading; ties keep canonical order.
    /// </summary>
    public List<Neighbor> FindNeighbors(string word, int maxCount = 50, float maxDistance = 0.5f)
    {
        var cacheKey = $"{word}:{maxCount}:{maxDistance:F2}";
        if (_neighborCache.TryGetValue(cacheKey, out var cached))
            return cached;

        int perFinder = Math.Max(CandidatesPerFinder, 8 * maxCount);
        var best = new Dictionary<string, (float Distance, int Row)>(StringComparer.OrdinalIgnoreCase);
        var coordinates = CoordinatesOf(word);
        var pronunciations = PronunciationsOf(word);
        for (int p = 0; p < pronunciations.Count; p++)
        {
            var sounds = pronunciations[p];
            var candidates = new HashSet<int>(SharingMostPairs(sounds, perFinder));
            candidates.UnionWith(NearestInCoordinates(coordinates[p], perFinder, candidates));

            foreach (int row in candidates)
            {
                if (_words[row].Equals(word, StringComparison.OrdinalIgnoreCase)) continue;
                float distance = PhoneticDistance.Between(sounds, _sounds[row]);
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

    /// <summary>The readings sharing the most pairs of sounds with these; ties go to the closer length, then canonical order.</summary>
    private List<int> SharingMostPairs(Phoneme[] sounds, int count)
    {
        var shared = ArrayPool<int>.Shared.Rent(_words.Length);
        try
        {
            Array.Clear(shared, 0, _words.Length);
            var touched = new List<int>();
            int most = 0;
            foreach (var pair in PairsOf(sounds, learn: false))
                if (_readingsWithPair.TryGetValue(pair, out var holders))
                    foreach (int row in holders)
                    {
                        if (shared[row]++ == 0) touched.Add(row);
                        most = Math.Max(most, shared[row]);
                    }

            // Gather by how many pairs are shared, from the most down, until there are enough.
            var byShared = new List<int>?[most + 1];
            foreach (int row in touched)
                (byShared[shared[row]] ??= new List<int>()).Add(row);
            var chosen = new List<int>(count);
            for (int s = most; s > 0 && chosen.Count < count; s--)
            {
                if (byShared[s] is not { } rows) continue;
                rows.Sort((x, y) =>
                {
                    int c = Math.Abs(_sounds[x].Length - sounds.Length).CompareTo(Math.Abs(_sounds[y].Length - sounds.Length));
                    return c != 0 ? c : x.CompareTo(y);
                });
                chosen.AddRange(rows.Take(count - chosen.Count));
            }
            return chosen;
        }
        finally
        {
            ArrayPool<int>.Shared.Return(shared);
        }
    }

    /// <summary>The readings nearest to this coordinate (straight-line distance).</summary>
    private List<int> NearestInCoordinates(float[] coordinate, int count, IReadOnlySet<int> likely)
    {
        // The farthest kept comes out first; equally far, the later reading — so the readings kept
        // are the nearest, the earlier of equally near ones, whatever order they are met in.
        var nearest = new PriorityQueue<int, (float Distance, int Row)>(count + 1, Farthest);
        var bound = (Distance: float.PositiveInfinity, Row: int.MaxValue); // once full: the farthest kept
        Span<float> query = stackalloc float[Axes];
        Project(coordinate, query);

        void Consider(int row)
        {
            var key = (SquaredDistance(coordinate, _coordinates[row]), row);
            if (nearest.Count < count)
            {
                nearest.Enqueue(row, key);
                if (nearest.Count == count) nearest.TryPeek(out _, out bound);
            }
            else if (Farthest.Compare(key, bound) > 0)
            {
                nearest.EnqueueDequeue(row, key);
                nearest.TryPeek(out _, out bound);
            }
        }

        // Readings likely near (those sharing the most pairs of sounds) first: they tighten the
        // bound from the start.
        foreach (int row in likely) Consider(row);
        for (int row = 0; row < _coordinates.Length; row++)
        {
            // Most readings are far. Along the main axes alone a reading is never farther than it
            // truly is, so one already too far there is passed over without its full distance (the
            // margin keeps rounding from passing over one that would be kept).
            if (FartherAlongAxes(query, row, bound.Distance * 1.001f + 1e-6f)) continue;
            if (!likely.Contains(row)) Consider(row);
        }
        var rows = new List<int>(nearest.Count);
        while (nearest.Count > 0) rows.Add(nearest.Dequeue());
        return rows;
    }

    // Orders the kept readings farthest first, and of equally far ones the later first.
    private static readonly Comparer<(float Distance, int Row)> Farthest =
        Comparer<(float Distance, int Row)>.Create((a, b) =>
        {
            int c = b.Distance.CompareTo(a.Distance);
            return c != 0 ? c : b.Row.CompareTo(a.Row);
        });

    // How many main axes the nearest-coordinates search first looks along.
    private const int Axes = 32, Half = Axes / 2;

    // Whether a reading is farther from the query than the bound along the main axes alone: the
    // first half of them first, the second half only for a reading not yet too far.
    private bool FartherAlongAxes(ReadOnlySpan<float> query, int row, float bound)
    {
        if (float.IsPositiveInfinity(bound)) return false;
        float along = SquaredDistance(query[..Half], _onFirstAxes.AsSpan(row * Half, Half));
        return along > bound || along + SquaredDistance(query[Half..], _onLaterAxes.AsSpan(row * Half, Half)) > bound;
    }

    private void Project(float[] coordinate, Span<float> onAxes)
    {
        for (int k = 0; k < _axes.Length; k++)
        {
            var axis = _axes[k];
            var sum = Vector<float>.Zero;
            int i = 0;
            for (; i <= axis.Length - Vector<float>.Count; i += Vector<float>.Count)
                sum += new Vector<float>(axis, i) * new Vector<float>(coordinate, i);
            float total = Vector.Sum(sum);
            for (; i < axis.Length; i++) total += axis[i] * coordinate[i];
            onAxes[k] = total;
        }
    }

    // The directions the coordinates vary most along (principal axes), orthonormal: found from a
    // sample of the readings by repeatedly multiplying by their covariance and
    // re-orthonormalizing. Any orthonormal directions would keep the search exact; these make
    // it fast, since along them most readings are already far.
    private static float[][] MainAxes(float[][] coordinates, int count)
    {
        int dims = coordinates.Length == 0 ? 0 : coordinates[0].Length;
        count = Math.Min(count, dims);
        int stride = Math.Max(1, coordinates.Length / 4000);
        var sample = new List<float[]>();
        for (int i = 0; i < coordinates.Length; i += stride) sample.Add(coordinates[i]);

        var mean = new double[dims];
        foreach (var c in sample) for (int i = 0; i < dims; i++) mean[i] += c[i];
        for (int i = 0; i < dims; i++) mean[i] /= Math.Max(1, sample.Count);
        var covariance = new double[dims, dims];
        var centered = new double[dims];
        foreach (var c in sample)
        {
            for (int i = 0; i < dims; i++) centered[i] = c[i] - mean[i];
            for (int i = 0; i < dims; i++)
                for (int j = i; j < dims; j++)
                    covariance[i, j] += centered[i] * centered[j];
        }
        for (int i = 0; i < dims; i++)
            for (int j = 0; j < i; j++)
                covariance[i, j] = covariance[j, i];

        // Start from the coordinate directions themselves, so the result is the same every load.
        var axes = new double[count][];
        for (int k = 0; k < count; k++) { axes[k] = new double[dims]; axes[k][k] = 1.0; }
        for (int iteration = 0; iteration < 30; iteration++)
        {
            for (int k = 0; k < count; k++)
            {
                var next = new double[dims];
                for (int i = 0; i < dims; i++)
                {
                    double sum = 0;
                    for (int j = 0; j < dims; j++) sum += covariance[i, j] * axes[k][j];
                    next[i] = sum;
                }
                axes[k] = next;
            }
            Orthonormalize(axes);
        }
        return axes.Select(a => a.Select(x => (float)x).ToArray()).ToArray();
    }

    private static void Orthonormalize(double[][] axes)
    {
        for (int k = 0; k < axes.Length; k++)
        {
            for (int p = 0; p < k; p++)
            {
                double dot = 0;
                for (int i = 0; i < axes[k].Length; i++) dot += axes[k][i] * axes[p][i];
                for (int i = 0; i < axes[k].Length; i++) axes[k][i] -= dot * axes[p][i];
            }
            double norm = Math.Sqrt(axes[k].Sum(x => x * x));
            if (norm < 1e-12) { Array.Clear(axes[k]); continue; } // no variation left along it
            for (int i = 0; i < axes[k].Length; i++) axes[k][i] /= norm;
        }
    }

    private static float SquaredDistance(float[] a, float[] b) => SquaredDistance(a.AsSpan(), b.AsSpan());

    private static float SquaredDistance(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        var sum = Vector<float>.Zero;
        int i = 0;
        for (; i <= a.Length - Vector<float>.Count; i += Vector<float>.Count)
        {
            var d = new Vector<float>(a[i..]) - new Vector<float>(b[i..]);
            sum += d * d;
        }
        float total = Vector.Sum(sum);
        for (; i < a.Length; i++) { float d = a[i] - b[i]; total += d * d; }
        return total;
    }

    /// <summary>
    /// A reading's pairs of neighboring sounds, its first and last sound each paired with the
    /// word's edge (so alliteration and rhyme count). <paramref name="learn"/> gives new sounds
    /// an id (building the index); otherwise a sound no reading has pairs with nothing.
    /// </summary>
    private HashSet<long> PairsOf(Phoneme[] sounds, bool learn)
    {
        var pairs = new HashSet<long>();
        int previous = 0;
        foreach (var sound in sounds)
        {
            if (!_soundIds.TryGetValue(sound.Text, out int id))
            {
                if (!learn) { previous = -1; continue; }
                _soundIds[sound.Text] = id = _soundIds.Count + 1;
            }
            if (previous >= 0) pairs.Add(((long)previous << 32) | (uint)id);
            previous = id;
        }
        if (previous >= 0) pairs.Add((long)previous << 32);
        return pairs;
    }
}
