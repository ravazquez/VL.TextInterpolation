using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// SemanticSpace (docs/DESIGN.md §11): closeness by meaning via word embeddings. Uses a tiny
/// synthetic 2-D "meaning space" (animals vs vehicles) so the tests need no real embedding data.
/// </summary>
public class SemanticSpaceTests
{
    private static WordVectors Sample()
    {
        var v = new WordVectors();
        // x = "animal-ness", y = "vehicle-ness"
        v.Add("cat", new[] { 1f, 0f });
        v.Add("dog", new[] { 0.9f, 0.1f });
        v.Add("kitten", new[] { 0.95f, 0.05f });
        v.Add("car", new[] { 0f, 1f });
        v.Add("truck", new[] { 0.1f, 0.9f });
        return v;
    }

    [Fact]
    public void Closer_in_meaning_is_smaller_distance()
    {
        var space = new SemanticSpace(Sample());
        Assert.Equal(0f, space.Distance("cat", "cat"));
        Assert.True(space.Distance("cat", "dog") < space.Distance("cat", "car"));
    }

    [Fact]
    public void Proposes_nearest_by_meaning()
    {
        var space = new SemanticSpace(Sample());
        var nearest = space.Propose("cat", 2).ToList();

        Assert.Contains("kitten", nearest);   // closest in meaning to cat
        Assert.NotEqual("car", nearest[0]);   // a vehicle is not the nearest neighbour
    }

    [Fact]
    public void Unknown_word_has_no_data()
    {
        var space = new SemanticSpace(Sample());
        Assert.Empty(space.Propose("airplane", 5));   // no vector → can't propose
        Assert.Equal(1f, space.Distance("airplane", "cat"));
    }

    [Fact]
    public void Morphs_through_meaning_to_the_target()
    {
        var v = Sample();
        v.Add("pet", new[] { 0.7f, 0.3f });       // bridge words between the clusters
        v.Add("vehicle", new[] { 0.3f, 0.7f });

        var morph = new TextLerp("cat", "car", new Navigator(new SemanticSpace(v)));
        Assert.Equal("cat", morph.Sample(0f).Text);
        Assert.Equal("car", morph.Sample(1f).Text);
    }

    [Fact]
    public void Loader_parses_numberbatch_keys_and_subsets_by_language()
    {
        const string data =
            "3 2\n" +              // header
            "/c/en/cat 1 0\n" +
            "/c/en/dog 0.9 0.1\n" +
            "/c/es/gato 1 0\n";

        using var reader = new StringReader(data);
        var en = NumberbatchLoader.LoadFrom(reader, languages: new HashSet<string> { "en" });

        Assert.Equal(2, en.Count);
        Assert.True(en.Contains("cat"));
        Assert.False(en.Contains("gato"));   // filtered out (es)
    }

    [Fact]
    public void Loader_respects_a_word_allowlist()
    {
        const string data =
            "/c/en/cat 1 0\n" +
            "/c/en/dog 0.9 0.1\n" +
            "/c/en/car 0 1\n";

        using var reader = new StringReader(data);
        var subset = NumberbatchLoader.LoadFrom(reader, words: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cat", "car" });

        Assert.Equal(2, subset.Count);
        Assert.True(subset.Contains("cat"));
        Assert.True(subset.Contains("car"));
        Assert.False(subset.Contains("dog"));   // not in the allowlist
    }
}
