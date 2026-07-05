using System.Numerics;
using System.Runtime.InteropServices;

namespace VL.TextInterpolation.Semantic;

/// <summary>
/// A store of word embeddings with cosine distance and nearest-neighbour lookup — the data behind
/// <see cref="VL.TextInterpolation.Navigation.SemanticSpace"/> (docs/DESIGN.md §11, §13). Vectors
/// are normalised on insert (so cosine = dot product). Nearest search is exact but **SIMD-vectorised
/// and parallelised**, which keeps it fast over the full (millions-of-words) vocabulary without
/// trimming — lerp planning is one-time, so a few-ms-to-second scan is fine. (A graph ANN index is
/// a future option only if per-frame or tens-of-millions-scale queries are needed.)
/// </summary>
public sealed class WordVectors
{
    private readonly Dictionary<string, int> _index = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _words = new();
    private readonly List<string> _langs = new();    // ISO code per word ("" = unknown), parallel to _words
    private readonly List<float[]> _vectors = new(); // unit-normalised, parallel to _words
    private int _dim = -1;

    /// <summary>Number of stored words.</summary>
    public int Count => _words.Count;

    /// <summary>All stored words.</summary>
    public IReadOnlyList<string> Words => _words;

    /// <summary>Vector dimensionality (-1 if empty). Internal — used by the index.</summary>
    internal int Dim => _dim;

    /// <summary>Normalised vector at a row index (parallel to <see cref="Words"/>).</summary>
    internal float[] RawVector(int row) => _vectors[row];

    /// <summary>Row index of a word, or -1 if absent.</summary>
    internal int Row(string word) => _index.TryGetValue(word, out int i) ? i : -1;

    /// <summary>Word at a row index.</summary>
    internal string WordAt(int row) => _words[row];

    /// <summary>The word's ISO language code, or "" when unknown / not stored.</summary>
    public string LanguageOf(string word)
        => _index.TryGetValue(word, out int row) ? _langs[row] : string.Empty;

    /// <summary>Language at a row index ("" = unknown).</summary>
    internal string LanguageAt(int row) => _langs[row];

    /// <summary>Adds a word with an unknown language. See <see cref="Add(string, string, float[])"/>.</summary>
    public void Add(string word, float[] vector) => Add(word, string.Empty, vector);

    /// <summary>
    /// Adds a word, its language, and its vector (stored normalised). Re-adding an existing word
    /// replaces its vector and language — the caller (e.g. the loader's language-priority rule)
    /// decides which entry wins a same-spelling collision across languages. No-op for empty/zero
    /// input or a dimension mismatch.
    /// </summary>
    public void Add(string word, string language, float[] vector)
    {
        if (string.IsNullOrEmpty(word) || vector is null || vector.Length == 0) return;
        var unit = Normalize(vector);
        if (unit is null) return;

        if (_dim < 0) _dim = unit.Length;
        else if (unit.Length != _dim) return;

        if (_index.TryGetValue(word, out int existing))
        {
            _vectors[existing] = unit;
            _langs[existing] = language ?? string.Empty;
        }
        else
        {
            _index[word] = _words.Count;
            _words.Add(word);
            _langs.Add(language ?? string.Empty);
            _vectors.Add(unit);
        }
    }

    /// <summary>Whether the store has a vector for <paramref name="word"/>.</summary>
    public bool Contains(string word) => _index.ContainsKey(word);

    /// <summary>
    /// Cosine distance: 0 = identical direction, 0.5 ≈ unrelated, 1 = opposite. Returns 1 if either
    /// word has no vector (a space is unavailable for words it lacks data on — docs/DESIGN.md §11).
    /// </summary>
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return 0f;
        if (!_index.TryGetValue(a, out int ia) || !_index.TryGetValue(b, out int ib)) return 1f;
        return CosineToDistance(Dot(_vectors[ia], _vectors[ib]));
    }

    /// <summary>Nearest words to <paramref name="word"/> by cosine distance, ascending. Empty if unknown.</summary>
    public IReadOnlyList<Neighbor> Nearest(string word, int count)
    {
        if (count <= 0 || !_index.TryGetValue(word, out int queryIndex))
            return Array.Empty<Neighbor>();

        var query = _vectors[queryIndex];
        var vectors = _vectors;
        int n = vectors.Count;

        // Similarity to every word, in parallel (the heavy part).
        var sims = new float[n];
        Parallel.For(0, n, i => sims[i] = Dot(query, vectors[i]));

        // Keep the `count` highest similarities (excluding self) via a bounded min-heap.
        var heap = new PriorityQueue<int, float>(count);
        for (int i = 0; i < n; i++)
        {
            if (i == queryIndex) continue;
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
            var bytes = reader.ReadBytes(byteCount);
            if (bytes.Length != byteCount)
                throw new EndOfStreamException($"Vector data ends mid-row ({i + 1} of {count}).");
            var vector = new float[dim];
            Buffer.BlockCopy(bytes, 0, vector, 0, byteCount);
            store._index[word] = store._words.Count;
            store._words.Add(word);
            store._langs.Add(lang);
            store._vectors.Add(vector);
        }
        return store;
    }
}
