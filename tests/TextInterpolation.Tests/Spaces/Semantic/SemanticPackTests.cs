using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Round-trips a preprocessed semantic pack (vectors + IVF index) through disk and verifies the
/// loaded copy behaves identically — the "preprocess once, load fast" path (docs/DESIGN.md §13).
/// </summary>
public class SemanticPackTests
{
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
    public void Saved_and_loaded_pack_matches_the_original()
    {
        var vectors = Clustered(n: 500, dim: 48, groups: 12, seed: 5);
        var index = new IvfIndex(vectors);
        string path = Path.Combine(Path.GetTempPath(), $"sempack-{Guid.NewGuid():N}.bin");

        try
        {
            SemanticPack.Save(path, vectors, index);
            var (loadedVectors, loadedIndex) = SemanticPack.Load(path);

            Assert.Equal(vectors.Count, loadedVectors.Count);

            // Distances and nearest neighbors match exactly across a sample of words.
            var rng = new Random(99);
            for (int t = 0; t < 20; t++)
            {
                string a = vectors.Words[rng.Next(vectors.Count)];
                string b = vectors.Words[rng.Next(vectors.Count)];
                Assert.Equal(vectors.Distance(a, b), loadedVectors.Distance(a, b), precision: 5);

                var original = index.Nearest(a, 8).Select(x => x.Word);
                var loaded = loadedIndex.Nearest(a, 8).Select(x => x.Word);
                Assert.Equal(original, loaded);
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Loading_a_non_pack_file_throws()
    {
        string path = Path.Combine(Path.GetTempPath(), $"notpack-{Guid.NewGuid():N}.bin");
        File.WriteAllText(path, "this is not a semantic pack");
        try
        {
            Assert.Throws<InvalidDataException>(() => SemanticPack.Load(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Loading_a_truncated_pack_fails_cleanly()
    {
        var vectors = Clustered(n: 300, dim: 16, groups: 6, seed: 7);
        var index = new IvfIndex(vectors);
        string path = Path.Combine(Path.GetTempPath(), $"sempack-{Guid.NewGuid():N}.bin");
        try
        {
            SemanticPack.Save(path, vectors, index);
            var bytes = File.ReadAllBytes(path);

            // Cut the file at several points; every cut must throw InvalidDataException
            // (with the rebuild hint), never OOM, hang, or a random cast/copy exception.
            foreach (var fraction in new[] { 0.1, 0.5, 0.9, 0.999 })
            {
                File.WriteAllBytes(path, bytes.AsSpan(0, (int)(bytes.Length * fraction)).ToArray());
                var e = Assert.Throws<InvalidDataException>(() => SemanticPack.Load(path));
                Assert.Contains("PackBuilder", e.Message);
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Garbage_counts_after_a_valid_header_fail_cleanly_without_allocating()
    {
        string path = Path.Combine(Path.GetTempPath(), $"sempack-{Guid.NewGuid():N}.bin");
        try
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(0x564C5350u); // magic "VLSP"
                writer.Write(2);           // version
                writer.Write(-40);         // "dim" — hostile
                writer.Write(int.MaxValue); // "count" — hostile
            }
            Assert.Throws<InvalidDataException>(() => SemanticPack.Load(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void An_empty_store_indexes_to_an_empty_index()
    {
        var index = new IvfIndex(new WordVectors());
        Assert.Empty(index.Nearest("anything", 5));
    }
}
