namespace VL.TextInterpolation.Semantic;

/// <summary>
/// A store of word embeddings with cosine-based distance and nearest-neighbour lookup — the
/// data behind <see cref="VL.TextInterpolation.Navigation.SemanticSpace"/> (docs/DESIGN.md §11).
/// Vectors are normalised on insert, so cosine similarity is a dot product. Brute-force nearest
/// search is fine for a subsetted vocabulary; an ANN index is a later upgrade.
/// </summary>
public sealed class WordVectors
{
    private readonly Dictionary<string, float[]> _unit = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Number of stored words.</summary>
    public int Count => _unit.Count;

    /// <summary>All stored words.</summary>
    public IReadOnlyCollection<string> Words => _unit.Keys;

    /// <summary>Adds a word and its vector (stored normalised). No-op for empty input or a zero vector.</summary>
    public void Add(string word, float[] vector)
    {
        if (string.IsNullOrEmpty(word) || vector is null || vector.Length == 0) return;
        var unit = Normalize(vector);
        if (unit is not null) _unit[word] = unit;
    }

    /// <summary>Whether the store has a vector for <paramref name="word"/>.</summary>
    public bool Contains(string word) => _unit.ContainsKey(word);

    /// <summary>
    /// Cosine distance: 0 = identical direction, 0.5 ≈ unrelated, 1 = opposite. Returns 1 if either
    /// word has no vector (a space is unavailable for words it lacks data on — docs/DESIGN.md §11).
    /// </summary>
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return 0f;
        if (!_unit.TryGetValue(a, out var va) || !_unit.TryGetValue(b, out var vb)) return 1f;
        return CosineToDistance(Dot(va, vb));
    }

    /// <summary>Nearest words to <paramref name="word"/> by cosine distance, ascending. Empty if unknown.</summary>
    public IReadOnlyList<(string Word, float Distance)> Nearest(string word, int count)
    {
        if (count <= 0 || !_unit.TryGetValue(word, out var query))
            return Array.Empty<(string, float)>();

        var results = new List<(string Word, float Distance)>(_unit.Count);
        foreach (var (candidate, vector) in _unit)
        {
            if (candidate.Equals(word, StringComparison.OrdinalIgnoreCase)) continue;
            results.Add((candidate, CosineToDistance(Dot(query, vector))));
        }

        results.Sort((x, y) => x.Distance.CompareTo(y.Distance));
        return count < results.Count ? results.GetRange(0, count) : results;
    }

    private static float[]? Normalize(float[] vector)
    {
        double sumSq = 0;
        foreach (var v in vector) sumSq += (double)v * v;
        if (sumSq <= 0) return null;

        float inv = (float)(1.0 / Math.Sqrt(sumSq));
        var unit = new float[vector.Length];
        for (int i = 0; i < vector.Length; i++) unit[i] = vector[i] * inv;
        return unit;
    }

    private static float Dot(float[] a, float[] b)
    {
        int n = Math.Min(a.Length, b.Length);
        float sum = 0f;
        for (int i = 0; i < n; i++) sum += a[i] * b[i];
        return sum;
    }

    // cosine in [-1,1] → distance in [0,1]
    private static float CosineToDistance(float cosine) => Math.Clamp((1f - cosine) * 0.5f, 0f, 1f);
}
