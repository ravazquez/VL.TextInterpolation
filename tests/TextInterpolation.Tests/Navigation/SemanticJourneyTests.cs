using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The vector-interpolation journey (the "gradient between A and B"): walk the straight line
/// between two word vectors and snap each point to the nearest real word — distinct from the
/// neighbour-graph walk of <see cref="Navigator"/>.
/// </summary>
public class SemanticJourneyTests
{
    [Fact]
    public void Journey_follows_the_line_through_the_between_word()
    {
        var v = new WordVectors();
        v.Add("start", new[] { 1f, 0f });
        v.Add("middle", new[] { 0.7071f, 0.7071f }); // on the arc from start to end
        v.Add("end", new[] { 0f, 1f });
        v.Add("off", new[] { -1f, 0f });             // distractor off the line
        var space = new SemanticSpace(v, buildIndex: false);

        var path = space.Journey("start", "end", steps: 8);

        Assert.Equal("start", path[0]);
        Assert.Equal("end", path[^1]);
        Assert.Contains("middle", path);     // the line passes through it
        Assert.DoesNotContain("off", path);  // it never does
    }

    [Fact]
    public void Journey_falls_back_to_endpoints_when_a_word_is_missing()
    {
        var v = new WordVectors();
        v.Add("start", new[] { 1f, 0f });
        var space = new SemanticSpace(v, buildIndex: false);

        Assert.Equal(new[] { "start", "unknown" }, space.Journey("start", "unknown"));
    }
}
