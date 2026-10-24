using System.Numerics;
using System.Runtime.InteropServices;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// A store of word embeddings with cosine distance and nearest-neighbor lookup — the data behind
/// <see cref="Semantic"/> (docs/DESIGN.md §11, §13). Vectors
/// are normalized on insert (so cosine = dot product). Nearest search is exact but **SIMD-vectorised
/// and parallelised**, which keeps it fast over the full (millions-of-words) vocabulary without
/// trimming — lerp planning is one-time, so a few-ms-to-second scan is fine. (A graph ANN index is
/// a future option only if per-frame or tens-of-millions-scale queries are needed.)
/// </summary>
internal sealed class WordVectors
{
    private readonly Dictionary<string, List<int>> _index = new(StringComparer.OrdinalIgnoreCase); // spelling -> rows (one per language)
    private readonly List<string> _words = new();
    private readonly List<string> _langs = new();    // ISO code per word, parallel to _words
    private readonly List<float[]> _vectors = new(); // unit-normalized, parallel to _words
    private readonly List<string> _points = new();   // the point a reading shares with its translations, parallel to _words ("" = none)
    private int _dim = -1;

    /// <summary>Number of stored words.</summary>
    public int Count => _words.Count;

    /// <summary>All stored words.</summary>
    public IReadOnlyList<string> Words => _words;

    /// <summary>Vector dimensionality (-1 if empty). Internal — used by the index.</summary>
    internal int Dim => _dim;

    /// <summary>Normalized vector at a row index (parallel to <see cref="Words"/>).</summary>
    internal float[] RawVector(int row) => _vectors[row];

    /// <summary>All rows of a spelling (one per language holding it), or null if absent.</summary>
    internal IReadOnlyList<int>? Rows(string word) => _index.TryGetValue(word, out var rows) ? rows : null;

    /// <summary>Word at a row index.</summary>
    internal string WordAt(int row) => _words[row];

    /// <summary>
    /// The languages this spelling has readings in — always the full set, never collapsed
    /// or substituted (a spelling shared by Spanish and English reports both). Empty when
    /// the word is not stored. Language is a property of a READING; a spelling simply has
    /// as many languages as it has readings.
    /// </summary>
    public IReadOnlyList<string> LanguagesOf(string word)
    {
        if (!_index.TryGetValue(word, out var rows)) return Array.Empty<string>();
        return rows.Select(r => _langs[r])
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>Language at a row index.</summary>
    internal string LanguageAt(int row) => _langs[row];

    /// <summary>
    /// The point a reading shares with its translations — named by the English word they all
    /// translate (Spanish perro and French chien carry "dog"; English dog carries itself) — or
    /// empty when the data knows no translation for it.
    /// </summary>
    internal string PointAt(int row) => _points[row];

    /// <summary>
    /// Adds a word, its language, and its vector (stored normalized). A word is a
    /// (spelling, language) pair: the same spelling in several languages keeps EVERY
    /// reading — languages combine symmetrically, load order means nothing. Re-adding the
    /// same (spelling, language) replaces that reading's vector. Every reading has a language;
    /// no-op for an empty word, a zero vector or a dimension mismatch. The optional
    /// <paramref name="point"/> is the point the reading shares with its translations (see <see cref="PointAt"/>).
    /// </summary>
    public void Add(string word, string language, float[] vector, string? point = null)
    {
        if (string.IsNullOrWhiteSpace(language))
            throw new ArgumentException($"'{word}' has no language — every reading names its language.", nameof(language));
        if (string.IsNullOrEmpty(word) || vector is null || vector.Length == 0) return;
        var unit = Normalize(vector);
        if (unit is null) return;

        if (_dim < 0) _dim = unit.Length;
        else if (unit.Length != _dim) return;

        language ??= string.Empty;
        if (_index.TryGetValue(word, out var rows))
        {
            foreach (int row in rows)
            {
                if (string.Equals(_langs[row], language, StringComparison.OrdinalIgnoreCase))
                {
                    _vectors[row] = unit; // same reading re-added: refresh its vector
                    _points[row] = point ?? string.Empty;
                    return;
                }
            }
            rows.Add(_words.Count); // a new language's reading of an existing spelling
        }
        else
        {
            _index[word] = new List<int>(1) { _words.Count };
        }

        _words.Add(word);
        _langs.Add(language);
        _vectors.Add(unit);
        _points.Add(point ?? string.Empty);
    }

    /// <summary>Whether the store has a vector for <paramref name="word"/>.</summary>
    public bool Contains(string word) => _index.ContainsKey(word);

    /// <summary>
    /// Cosine distance: 0 = identical direction, 0.5 ≈ unrelated, 1 = opposite — and 0 for words
    /// at the same point: translations of one another (perro, chien and dog). Returns 1 if either
    /// word has no vector (a space is unavailable for words it lacks data on — docs/DESIGN.md §11).
    /// </summary>
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return 0f;
        if (!_index.TryGetValue(a, out var rowsA) || !_index.TryGetValue(b, out var rowsB)) return 1f;

        // Homographs: the closest pair of readings decides — the journey engages whichever
        // reading fits, by pure proximity.
        float best = float.NegativeInfinity;
        foreach (int ia in rowsA)
            foreach (int ib in rowsB)
            {
                if (_points[ia].Length > 0 && string.Equals(_points[ia], _points[ib], StringComparison.Ordinal)) return 0f;
                best = Math.Max(best, Dot(_vectors[ia], _vectors[ib]));
            }
        return CosineToDistance(best);
    }

    /// <summary>Nearest words to <paramref name="word"/> by cosine distance, ascending. Empty if unknown.</summary>
    public IReadOnlyList<Neighbor> Nearest(string word, int count)
    {
        if (count <= 0 || !_index.TryGetValue(word, out var queryRows))
            return Array.Empty<Neighbor>();

        var vectors = _vectors;
        int n = vectors.Count;

        // Similarity to every word, in parallel (the heavy part). A homograph queries with
        // ALL its readings; each candidate scores by its best-matching reading.
        var queries = queryRows.Select(r => vectors[r]).ToArray();
        var sims = new float[n];
        Parallel.For(0, n, i =>
        {
            float best = float.NegativeInfinity;
            foreach (var q in queries) best = Math.Max(best, Dot(q, vectors[i]));
            sims[i] = best;
        });

        // One candidate per SPELLING (a homograph is never proposed twice), scored by its
        // best-matching reading; the query itself is excluded.
        var bestRow = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < n; i++)
        {
            if (string.Equals(_words[i], word, StringComparison.OrdinalIgnoreCase)) continue;
            if (!bestRow.TryGetValue(_words[i], out int b) || sims[i] > sims[b]) bestRow[_words[i]] = i;
        }

        // Keep the `count` highest similarities via a bounded min-heap.
        var heap = new PriorityQueue<int, float>(count);
        foreach (int i in bestRow.Values)
        {
            float s = sims[i];
            if (heap.Count < count)
                heap.Enqueue(i, s);
            else if (heap.TryPeek(out _, out float min) && s > min)
            {
                heap.Dequeue();
                heap.Enqueue(i, s);
            }
        }

        var top = new List<Neighbor>(heap.Count);
        while (heap.Count > 0)
        {
            int i = heap.Dequeue();
            top.Add(new Neighbor(_words[i], CosineToDistance(sims[i])));
        }
        top.Reverse(); // heap drains lowest-similarity first → reverse to best-first
        return top;
    }

    private float[]? Normalize(float[] vector)
    {
        double sumSq = 0;
        foreach (var v in vector) sumSq += (double)v * v;
        if (sumSq <= 0) return null;

        float inv = (float)(1.0 / Math.Sqrt(sumSq));
        var unit = new float[vector.Length];
        for (int i = 0; i < vector.Length; i++) unit[i] = vector[i] * inv;
        return unit;
    }

    internal static float Dot(float[] a, float[] b)
    {
        int n = Math.Min(a.Length, b.Length);
        int width = Vector<float>.Count;
        var acc = Vector<float>.Zero;

        int i = 0;
        for (; i <= n - width; i += width)
            acc += new Vector<float>(a, i) * new Vector<float>(b, i);

        float sum = Vector.Dot(acc, Vector<float>.One);
        for (; i < n; i++) sum += a[i] * b[i];
        return sum;
    }

    internal static float CosineToDistance(float cosine) => Math.Clamp((1f - cosine) * 0.5f, 0f, 1f);

    // ── Binary serialisation (so a preprocessed store loads fast, not re-parsed) ──

    internal void WriteTo(BinaryWriter writer)
    {
        writer.Write(_dim);
        writer.Write(_words.Count);
        for (int i = 0; i < _words.Count; i++)
        {
            writer.Write(_words[i]);
            writer.Write(_langs[i]);
            writer.Write(_points[i]);
            writer.Write(MemoryMarshal.AsBytes<float>(_vectors[i].AsSpan()));
        }
    }

    internal static WordVectors ReadFrom(BinaryReader reader)
    {
        var store = new WordVectors();
        int dim = reader.ReadInt32();
        int count = reader.ReadInt32();

        // A corrupt/hostile file must fail cleanly, not drive allocations with garbage.
        if (dim <= 0 || dim > 65_536)
            throw new InvalidDataException($"Corrupt vector data: implausible dimension {dim}.");
        if (count < 0)
            throw new InvalidDataException($"Corrupt vector data: negative word count {count}.");

        store._dim = dim;
        int byteCount = dim * sizeof(float);

        for (int i = 0; i < count; i++)
        {
            string word = reader.ReadString();
            string lang = reader.ReadString();
            string point = reader.ReadString();
            var bytes = reader.ReadBytes(byteCount);
            if (bytes.Length != byteCount)
                throw new EndOfStreamException($"Vector data ends mid-row ({i + 1} of {count}).");
            var vector = new float[dim];
            Buffer.BlockCopy(bytes, 0, vector, 0, byteCount);
            if (!store._index.TryGetValue(word, out var rows))
                store._index[word] = rows = new List<int>(1);
            rows.Add(store._words.Count);
            store._words.Add(word);
            store._langs.Add(lang);
            store._vectors.Add(vector);
            store._points.Add(point);
        }
        return store;
    }
}
