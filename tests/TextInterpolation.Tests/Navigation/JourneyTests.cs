using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// End-to-end navigation: a semantic journey bridges intermediate words by meaning, and mixing
/// spaces (the "aggregation" idea, docs/DESIGN.md §5) routes the same morph differently. Uses small
/// deterministic vocabularies; the real-data trials (house→cat, cat→dog across mixes) run against
/// the gitignored Numberbatch pack.
/// </summary>
public class JourneyTests
{
    // A semantic chain laid out as angles on the unit circle: king (0°) → … → queen (90°),
    // so each word's nearest neighbour leans toward the goal. Plus far-away distractors.
    private static SemanticSpace MonarchSpace()
    {
        var v = new WordVectors();
        v.Add("king", new[] { 1.0f, 0.0f });
        v.Add("prince", new[] { 0.9f, 0.2f });
        v.Add("noble", new[] { 0.6f, 0.5f });
        v.Add("lady", new[] { 0.3f, 0.8f });
        v.Add("queen", new[] { 0.0f, 1.0f });
        v.Add("rock", new[] { -1.0f, -1.0f });
        v.Add("tree", new[] { -1.0f, 0.2f });
        return new SemanticSpace(v); // small store → exact search, no index
    }

    [Fact]
    public void Semantic_journey_bridges_intermediate_words()
    {
        var nav = new Navigator(MonarchSpace());

        var path = nav.Travel(Route.Between("king", "queen"));

        Assert.Equal("king", path[0]);
        Assert.Equal("queen", path[^1]);
        Assert.True(path.Count >= 3, $"expected a bridged path, got: {string.Join(" → ", path)}");
        Assert.Contains(path, w => w is "prince" or "noble" or "lady");
    }

    [Fact]
    public void Different_spaces_route_the_same_morph_differently()
    {
        // Orthographic: a one-edit spelling ladder cat → cot → cog → dog.
        var ortho = new OrthographicSpace(new[] { "cat", "cot", "cog", "dog", "bat", "bad" });

        // Semantic: a meaning chain cat → pet → hound → dog (unrelated to spelling).
        var vectors = new WordVectors();
        vectors.Add("cat", new[] { 1.0f, 0.0f });
        vectors.Add("pet", new[] { 0.7f, 0.4f });
        vectors.Add("hound", new[] { 0.3f, 0.8f });
        vectors.Add("dog", new[] { 0.0f, 1.0f });
        var semantic = new SemanticSpace(vectors);

        var spellingPath = new Navigator(ortho).Travel(Route.Between("cat", "dog"));
        var meaningPath = new Navigator(semantic).Travel(Route.Between("cat", "dog"));

        // Both complete the morph...
        Assert.Equal("cat", spellingPath[0]);
        Assert.Equal("dog", spellingPath[^1]);
        Assert.Equal("cat", meaningPath[0]);
        Assert.Equal("dog", meaningPath[^1]);

        // ...but by genuinely different routes (the sense changes the journey).
        Assert.NotEqual(spellingPath, meaningPath);
        Assert.Contains("cot", spellingPath);   // spelling ladder
        Assert.Contains("pet", meaningPath);     // meaning chain
    }

    [Fact]
    public void Blended_spaces_still_complete_the_morph()
    {
        var ortho = new OrthographicSpace(new[] { "cat", "cot", "cog", "dog" });
        var vectors = new WordVectors();
        vectors.Add("cat", new[] { 1.0f, 0.0f });
        vectors.Add("pet", new[] { 0.6f, 0.5f });
        vectors.Add("dog", new[] { 0.0f, 1.0f });
        var semantic = new SemanticSpace(vectors);

        var blend = new Navigator(new (ISpace, float)[] { (semantic, 0.5f), (ortho, 0.5f) });

        var path = blend.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
    }
}
