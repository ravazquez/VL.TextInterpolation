using System.Runtime.InteropServices;

namespace VL.TextInterpolation.Semantic;

/// <summary>
/// An inverted-file (IVF) approximate nearest-neighbour index over a <see cref="WordVectors"/>
/// store (docs/DESIGN.md §13). Built once — the "preprocess the dictionary" step — by clustering
/// the vectors; a query then scans only the few nearest clusters, so a nearest lookup is
/// milliseconds even over millions of words, keeping interactive (per-text-change) lerp planning
/// near real-time while preserving the full vocabulary. Approximate (recall tuned by cluster count
/// and probe count); a graph index (HNSW) is a possible future quality upgrade.
/// </summary>
public sealed class IvfIndex
{
    private readonly WordVectors _store;
    private readonly float[][] _centroids;  // K × dim, normalised
    private readonly int[][] _members;       // cluster → row indices
    private readonly int _probes;

    /// <summary>Builds the index (clusters the store's vectors).</summary>
    /// <param name="store">The vector store to index.</param>
    /// <param name="clusters">Number of clusters (default ≈ √N).</param>
    /// <param name="probes">Clusters scanned per query — higher = better recall, slower (default 16).</param>
    /// <param name="iterations">Clustering refinement passes (default 2).</param>
    /// <param name="seed">RNG seed for centroid initialisation (deterministic).</param>
    public IvfIndex(WordVectors store, int? clusters = null, int probes = 16, int iterations = 2, int seed = 1)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        int n = store.Count;

        if (n == 0)
        {
            // An empty store indexes to an empty index (Nearest finds nothing) rather than crashing.
            _centroids = Array.Empty<float[]>();
            _members = Array.Empty<int[]>();
            _probes = 0;
            return;
        }

        int dim = Math.Max(0, store.Dim);
        int k = Math.Min(Math.Max(1, clusters ?? (int)Math.Sqrt(Math.Max(1, n))), Math.Max(1, n));

        // Initialise centroids from distinct random rows.
        var rng = new Random(seed);
        var picked = new HashSet<int>();
        while (picked.Count < k && picked.Count < n) picked.Add(rng.Next(n));
        _centroids = picked.Select(r => (float[])store.RawVector(r).Clone()).ToArray();
        k = _centroids.Length;
        _probes = Math.Clamp(probes, 1, k);

        var assignment = new int[n];
        int passes = Math.Max(1, iterations);
        for (int iter = 0; iter < passes; iter++)
        {
            Parallel.For(0, n, i => assignment[i] = NearestCentroid(store.RawVector(i)));
            if (iter == passes - 1) break;
            RecomputeCentroids(store, assignment, dim);
        }

        var lists = new List<int>[k];
        for (int c = 0; c < k; c++) lists[c] = new List<int>();
        for (int i = 0; i < n; i++) lists[assignment[i]].Add(i);
        _members = lists.Select(l => l.ToArray()).ToArray();
    }

    /// <summary>Approximate nearest words to <paramref name="word"/> by cosine distance, ascending.</summary>
    public IReadOnlyList<Neighbor> Nearest(string word, int count)
    {
        if (count <= 0) return Array.Empty<Neighbor>();
        var queryRows = _store.Rows(word);
        if (queryRows is null || _centroids.Length == 0) return Array.Empty<Neighbor>();

        // A homograph queries with ALL its readings; each candidate SPELLING keeps its best
        // score over all its readings — so a homograph is never proposed twice.
        var best = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        int k = _centroids.Length;
        foreach (int queryRow in queryRows)
        {
            var query = _store.RawVector(queryRow);

            // Rank clusters, keep the closest `probes`.
            var ranked = new (int Cluster, float Sim)[k];
            for (int c = 0; c < k; c++) ranked[c] = (c, WordVectors.Dot(query, _centroids[c]));
            Array.Sort(ranked, (a, b) => b.Sim.CompareTo(a.Sim));

            for (int p = 0; p < _probes; p++)
            {
                foreach (int i in _members[ranked[p].Cluster])
                {
                    string candidate = _store.WordAt(i);
                    if (string.Equals(candidate, word, StringComparison.OrdinalIgnoreCase)) continue;
                    float s = WordVectors.Dot(query, _store.RawVector(i));
                    if (!best.TryGetValue(candidate, out float prev) || s > prev) best[candidate] = s;
                }
            }
        }

        return best
            .OrderByDescending(kv => kv.Value)
            .Take(count)
            .Select(kv => new Neighbor(kv.Key, WordVectors.CosineToDistance(kv.Value)))
            .ToList();
    }

    // Deserialisation constructor (built state restored from disk).
    private IvfIndex(WordVectors store, float[][] centroids, int[][] members, int probes)
    {
        _store = store;
        _centroids = centroids;
        _members = members;
        _probes = probes;
    }

    internal void WriteTo(BinaryWriter writer)
    {
        int dim = _centroids.Length > 0 ? _centroids[0].Length : 0;
        writer.Write(_probes);
        writer.Write(_centroids.Length);
        writer.Write(dim);
        foreach (var c in _centroids)
            writer.Write(MemoryMarshal.AsBytes<float>(c.AsSpan()));
        foreach (var m in _members)
        {
            writer.Write(m.Length);
            foreach (int row in m) writer.Write(row);
        }
    }

    internal static IvfIndex ReadFrom(BinaryReader reader, WordVectors store)
    {
        int probes = reader.ReadInt32();
        int k = reader.ReadInt32();
        int dim = reader.ReadInt32();

        // Bind the index to ITS vectors and fail cleanly on garbage instead of allocating from it.
        if (k < 0 || k > Math.Max(1, store.Count))
            throw new InvalidDataException($"Corrupt index data: implausible cluster count {k} for {store.Count} words.");
        if (k > 0 && dim != store.Dim)
            throw new InvalidDataException($"Corrupt index data: centroid dimension {dim} does not match the vectors ({store.Dim}).");
        int byteCount = dim * sizeof(float);

        var centroids = new float[k][];
        for (int c = 0; c < k; c++)
        {
            var bytes = reader.ReadBytes(byteCount);
            if (bytes.Length != byteCount)
                throw new EndOfStreamException($"Index data ends mid-centroid ({c + 1} of {k}).");
            var v = new float[dim];
            Buffer.BlockCopy(bytes, 0, v, 0, byteCount);
            centroids[c] = v;
        }

        var members = new int[k][];
        for (int c = 0; c < k; c++)
        {
            int len = reader.ReadInt32();
            if (len < 0 || len > store.Count)
                throw new InvalidDataException($"Corrupt index data: cluster {c} claims {len} members for {store.Count} words.");
            var arr = new int[len];
            for (int j = 0; j < len; j++)
            {
                int row = reader.ReadInt32();
                if (row < 0 || row >= store.Count)
                    throw new InvalidDataException($"Corrupt index data: member row {row} is outside the vector store.");
                arr[j] = row;
            }
            members[c] = arr;
        }

        return new IvfIndex(store, centroids, members, probes);
    }

    private int NearestCentroid(float[] vector)
    {
        int best = 0;
        float bestSim = float.NegativeInfinity;
        for (int c = 0; c < _centroids.Length; c++)
        {
            float s = WordVectors.Dot(vector, _centroids[c]);
            if (s > bestSim) { bestSim = s; best = c; }
        }
        return best;
    }

    private void RecomputeCentroids(WordVectors store, int[] assignment, int dim)
    {
        int k = _centroids.Length;
        var sums = new float[k][];
        var counts = new int[k];
        for (int c = 0; c < k; c++) sums[c] = new float[dim];

        for (int i = 0; i < store.Count; i++)
        {
            var v = store.RawVector(i);
            int c = assignment[i];
            counts[c]++;
            var s = sums[c];
            for (int d = 0; d < dim; d++) s[d] += v[d];
        }

        for (int c = 0; c < k; c++)
        {
            if (counts[c] == 0) continue; // keep previous centroid for empty clusters
            var s = sums[c];
            for (int d = 0; d < dim; d++) s[d] /= counts[c];
            NormalizeInPlace(s);
            _centroids[c] = s;
        }
    }

    private static void NormalizeInPlace(float[] v)
    {
        double sumSq = 0;
        foreach (var x in v) sumSq += (double)x * x;
        if (sumSq <= 0) return;
        float inv = (float)(1.0 / Math.Sqrt(sumSq));
        for (int i = 0; i < v.Length; i++) v[i] *= inv;
    }
}
