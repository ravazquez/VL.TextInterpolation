using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// End-to-end navigation: a semantic journey bridges intermediate words by meaning, and mixing
/// spaces (the "aggregation" idea, docs/DESIGN.md §5) routes the same lerp differently. Uses small
/// deterministic vocabularies; the real-data trials (house→cat, cat→dog across mixes) run against
/// the gitignored Numberbatch pack.
/// </summary>
public class JourneyTests
{
    // A semantic chain laid out as angles on the unit circle: king (0°) → … → queen (90°),
    // so each word's nearest neighbor leans toward the goal. Plus far-away distractors.
    private static Semantic MonarchSpace()
    {
        var v = new WordVectors();
        v.Add("king", "en", new[] { 1.0f, 0.0f });
        v.Add("prince", "en", new[] { 0.9f, 0.2f });
        v.Add("noble", "en", new[] { 0.6f, 0.5f });
        v.Add("lady", "en", new[] { 0.3f, 0.8f });
        v.Add("queen", "en", new[] { 0.0f, 1.0f });
        v.Add("rock", "en", new[] { -1.0f, -1.0f });
        v.Add("tree", "en", new[] { -1.0f, 0.2f });
        return new Semantic(v); // small store → exact search, no index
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
    public void Different_spaces_route_the_same_lerp_differently()
    {
        // Orthographic: a one-edit spelling ladder cat → cot → cog → dog.
        var ortho = new Orthographic(new[] { "cat", "cot", "cog", "dog", "bat", "bad" });

        // Semantic: a meaning chain cat → pet → hound → dog (unrelated to spelling).
        var vectors = new WordVectors();
        vectors.Add("cat", "en", new[] { 1.0f, 0.0f });
        vectors.Add("pet", "en", new[] { 0.7f, 0.4f });
        vectors.Add("hound", "en", new[] { 0.3f, 0.8f });
        vectors.Add("dog", "en", new[] { 0.0f, 1.0f });
        var semantic = new Semantic(vectors);

        var spellingPath = new Navigator(ortho).Travel(Route.Between("cat", "dog"));
        var meaningPath = new Navigator(semantic).Travel(Route.Between("cat", "dog"));

        // Both complete the lerp...
        Assert.Equal("cat", spellingPath[0]);
        Assert.Equal("dog", spellingPath[^1]);
        Assert.Equal("cat", meaningPath[0]);
        Assert.Equal("dog", meaningPath[^1]);

        // ...but by genuinely different routes (the space changes the journey).
        Assert.NotEqual(spellingPath, meaningPath);
        Assert.Contains("cot", spellingPath);   // spelling ladder
        Assert.Contains("pet", meaningPath);     // meaning chain
    }

    [Fact]
    public void Blended_spaces_still_complete_the_lerp()
    {
        var ortho = new Orthographic(new[] { "cat", "cot", "cog", "dog" });
        var vectors = new WordVectors();
        vectors.Add("cat", "en", new[] { 1.0f, 0.0f });
        vectors.Add("pet", "en", new[] { 0.6f, 0.5f });
        vectors.Add("dog", "en", new[] { 0.0f, 1.0f });
        var semantic = new Semantic(vectors);

        var blend = new Navigator(new ISpace[] { semantic, ortho }, new[] { 0.5f, 0.5f });

        var path = blend.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
    }
}
