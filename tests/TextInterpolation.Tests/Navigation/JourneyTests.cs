using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// End-to-end navigation on real data: a semantic journey bridges intermediate words by meaning,
/// and mixing spaces (the "aggregation" idea, docs/DESIGN.md §5) routes the same lerp
/// differently. Meaning is the English semantic pack; spelling its vocabulary.
/// </summary>
public class JourneyTests
{
    [Fact]
    public void Semantic_journey_bridges_intermediate_words()
    {
        var meaning = RealData.LoadSemantic("en");

        var path = new Navigator(new[] { new SpaceOptions(meaning, Mode: TravelMode.Walk) }).Travel(Route.Between("rain", "snow"));

        Assert.Equal("rain", path[0]);
        Assert.Equal("snow", path[^1]);
        Assert.True(path.Count >= 3, $"expected a bridged path, got: {string.Join(" → ", path)}");
        Assert.All(path, w => Assert.Contains(w, meaning.Elements));

        // Every step is a smaller move in meaning than the leap it replaces.
        float leap = meaning.Distance("rain", "snow");
        for (int i = 1; i < path.Count; i++)
            Assert.True(meaning.Distance(path[i - 1], path[i]) < leap,
                $"{path[i - 1]} → {path[i]} is no smaller than rain → snow: {string.Join(" → ", path)}");
    }

    [Fact]
    public void Different_spaces_route_the_same_lerp_differently()
    {
        var spellingPath = new Navigator(RealData.Orthographic("en")).Travel(Route.Between("mouse", "horse"));
        var meaningPath = new Navigator(RealData.LoadSemantic("en")).Travel(Route.Between("mouse", "horse"));

        // Both complete the lerp...
        Assert.Equal("mouse", spellingPath[0]);
        Assert.Equal("horse", spellingPath[^1]);
        Assert.Equal("mouse", meaningPath[0]);
        Assert.Equal("horse", meaningPath[^1]);

        // ...but by genuinely different routes (the space changes the journey): spelling moves
        // one letter at a time, meaning takes steps that are leaps in spelling.
        Assert.NotEqual(spellingPath, meaningPath);
        for (int i = 1; i < spellingPath.Count; i++)
            Assert.Equal(1, RealData.LetterEdits(spellingPath[i - 1], spellingPath[i]));
        Assert.Contains(Enumerable.Range(1, meaningPath.Count - 1),
            i => RealData.LetterEdits(meaningPath[i - 1], meaningPath[i]) > 1);
    }

    [Fact]
    public void Blended_spaces_still_complete_the_lerp()
    {
        var blend = new Navigator(new[] { new SpaceOptions(RealData.LoadSemantic("en"), 0.5f), new SpaceOptions(RealData.Orthographic("en"), 0.5f) });

        var path = blend.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
    }
}
