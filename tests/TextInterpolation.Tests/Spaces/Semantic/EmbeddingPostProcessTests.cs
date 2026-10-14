using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// All-but-the-top (Mu &amp; Viswanath 2018): removing the common mean and dominant
/// directions must spread out a space whose vectors share a large common component —
/// that shared component is exactly what drags every cosine toward 1 and every
/// midpoint toward the hubs.
/// </summary>
public class EmbeddingPostProcessTests
{
    /// <summary>Vectors = one big shared direction + small individual noise (the anisotropy setup).</summary>
    private static WordVectors AnisotropicStore(int n, int dim, int seed)
    {
        var rng = new Random(seed);
        var common = new float[dim];
        for (int d = 0; d < dim; d++) common[d] = (float)(rng.NextDouble() * 2 - 1);

        var store = new WordVectors();
        for (int i = 0; i < n; i++)
        {
            var v = new float[dim];
            for (int d = 0; d < dim; d++)
                v[d] = common[d] * 5f + (float)(rng.NextDouble() * 2 - 1); // dominated by the shared part
            store.Add($"w{i}", "en", v);
        }
        return store;
    }

    private static float MeanPairwiseSimilarity(WordVectors store, int pairs, int seed)
    {
        var rng = new Random(seed);
        float sum = 0;
        for (int t = 0; t < pairs; t++)
        {
            int a = rng.Next(store.Count), b = rng.Next(store.Count);
            if (a == b) { t--; continue; }
            sum += 1f - 2f * store.Distance(store.Words[a], store.Words[b]); // distance → cosine
        }
        return sum / pairs;
    }

    [Fact]
    public void Removing_the_common_component_spreads_the_space_out()
    {
        var store = AnisotropicStore(n: 400, dim: 32, seed: 7);

        float before = MeanPairwiseSimilarity(store, pairs: 300, seed: 11);
        EmbeddingPostProcess.AllButTheTop(store, components: 1);
        float after = MeanPairwiseSimilarity(store, pairs: 300, seed: 11);

        // Sharing a dominant direction, everything looks alike; without it, structure shows.
        Assert.True(before > 0.9f, $"setup should be anisotropic (mean cos {before:F3})");
        Assert.True(after < before - 0.5f, $"transform should spread the space (mean cos {before:F3} -> {after:F3})");
    }

    [Fact]
    public void Rows_stay_unit_length_and_lookups_survive()
    {
        var store = AnisotropicStore(n: 100, dim: 16, seed: 3);
        EmbeddingPostProcess.AllButTheTop(store, components: 2);

        Assert.Equal(0f, store.Distance("w0", "w0"));
        Assert.True(store.Contains("w42"));
        // Unit rows: self-similarity via a fresh identical query would be exact; here we check
        // distances stay in [0,1] and are not NaN across a sample.
        var rng = new Random(5);
        for (int t = 0; t < 50; t++)
        {
            float d = store.Distance($"w{rng.Next(100)}", $"w{rng.Next(100)}");
            Assert.False(float.IsNaN(d));
            Assert.InRange(d, 0f, 1f);
        }
    }

    [Fact]
    public void Transform_is_deterministic()
    {
        var a = AnisotropicStore(n: 120, dim: 16, seed: 9);
        var b = AnisotropicStore(n: 120, dim: 16, seed: 9);
        EmbeddingPostProcess.AllButTheTop(a, components: 2);
        EmbeddingPostProcess.AllButTheTop(b, components: 2);

        for (int i = 0; i < 120; i += 7)
            for (int j = 0; j < 120; j += 11)
                Assert.Equal(a.Distance($"w{i}", $"w{j}"), b.Distance($"w{i}", $"w{j}"));
    }

    [Fact]
    public void Empty_store_and_zero_components_are_safe()
    {
        EmbeddingPostProcess.AllButTheTop(new WordVectors()); // no throw

        var store = AnisotropicStore(n: 50, dim: 8, seed: 1);
        EmbeddingPostProcess.AllButTheTop(store, components: 0); // mean-center + renormalize only
        Assert.True(store.Contains("w0"));
        Assert.InRange(store.Distance("w0", "w1"), 0f, 1f);
    }
}
