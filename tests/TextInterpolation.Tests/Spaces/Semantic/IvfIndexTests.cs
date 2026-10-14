using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The IVF index (docs/DESIGN.md §13): preprocess the vectors once, then fast approximate nearest
/// lookups. Verified against exact search on clustered synthetic data (recall) — embeddings have
/// cluster structure, so the index recovers most true neighbors.
/// </summary>
public class IvfIndexTests
{
    // Clustered synthetic vectors: G blobs, each point = blob center + small noise.
    private static WordVectors Clustered(int n, int dim, int groups, int seed)
    {
        var rng = new Random(seed);
        var centers = new float[groups][];
        for (int g = 0; g < groups; g++)
        {
            var c = new float[dim];
            for (int d = 0; d < dim; d++) c[d] = (float)(rng.NextDouble() * 2 - 1);
            centers[g] = c;
        }

        var store = new WordVectors();
        for (int i = 0; i < n; i++)
        {
            int g = rng.Next(groups);
            var v = new float[dim];
            for (int d = 0; d < dim; d++) v[d] = centers[g][d] + (float)(rng.NextDouble() * 0.2 - 0.1);
            store.Add($"w{i}", "en", v);
        }
        return store;
    }

    [Fact]
    public void Approximate_nearest_recalls_most_of_exact_search()
    {
        var store = Clustered(n: 4000, dim: 64, groups: 40, seed: 7);
        var index = new IvfIndex(store);

        int hits = 0, total = 0;
        var rng = new Random(11);
        for (int t = 0; t < 25; t++)
        {
            string q = store.Words[rng.Next(store.Count)];
            var exact = store.Nearest(q, 10).Select(x => x.Word).ToHashSet();
            var approx = index.Nearest(q, 10).Select(x => x.Word).ToHashSet();
            hits += exact.Count(approx.Contains);
            total += exact.Count;
        }

        // IVF is approximate, but on clustered data it should recover the large majority.
        Assert.True(hits >= total * 0.8, $"recall too low: {hits}/{total}");
    }

    [Fact]
    public void Index_returns_results_for_known_words_and_nothing_for_unknown()
    {
        var store = Clustered(n: 2000, dim: 32, groups: 20, seed: 3);
        var index = new IvfIndex(store);

        Assert.NotEmpty(index.Nearest(store.Words[0], 5));
        Assert.Empty(index.Nearest("definitely-not-in-the-store", 5));
    }
}
