using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Waypoint routing through TextLerp (docs/DESIGN.md §8): extra anchors every travelling
/// pair must pass through, in order. Pairs that don't travel take no detour.
/// </summary>
public class WaypointTests
{
    private static readonly string[] Ladder =
    {
        "cat", "cot", "cog", "dog", "hat", "hot", "hog", "bat", "bag", "big",
        "the", "fog", "log", "dot", "bad", "dad",
    };

    private static Navigator Nav() => new(new OrthographicSpace(Ladder));

    [Fact]
    public void The_journey_passes_through_the_waypoint_in_order()
    {
        var lerp = new TextLerp("cat", "dog", Nav(), waypoints: new[] { "hat" });

        var seen = SampleAll(lerp);
        Assert.Equal("cat", seen[0]);
        Assert.Equal("dog", seen[^1]);
        int atHat = seen.IndexOf("hat");
        Assert.True(atHat > 0, $"journey should pass through hat: {string.Join(" → ", seen)}");
        Assert.True(atHat < seen.Count - 1);
    }

    [Fact]
    public void Multiple_waypoints_are_visited_in_the_given_order()
    {
        var lerp = new TextLerp("cat", "dog", Nav(), waypoints: new[] { "bat", "hog" });

        var seen = SampleAll(lerp);
        int atBat = seen.IndexOf("bat");
        int atHog = seen.IndexOf("hog");
        Assert.True(atBat > 0, $"missing bat: {string.Join(" → ", seen)}");
        Assert.True(atHog > atBat, $"hog must come after bat: {string.Join(" → ", seen)}");
    }

    [Fact]
    public void Words_that_do_not_travel_take_no_detour()
    {
        // "the" is identical on both sides; only cat→dog journeys through the waypoint.
        var lerp = new TextLerp("the cat", "the dog", Nav(), waypoints: new[] { "hat" });

        for (int i = 0; i <= 40; i++)
        {
            var words = lerp.Sample(i / 40f).Text.Split(' ');
            Assert.Equal("the", words[0]);
        }
        Assert.Contains("hat", SampleAll(lerp).SelectMany(t => t.Split(' ')));
    }

    [Fact]
    public void Null_empty_and_whitespace_waypoints_mean_direct_travel()
    {
        var direct = new TextLerp("cat", "dog", Nav());
        var nullVia = new TextLerp("cat", "dog", Nav(), waypoints: null);
        var blankVia = new TextLerp("cat", "dog", Nav(), waypoints: new[] { "", "   " });

        for (int i = 0; i <= 10; i++)
        {
            float p = i / 10f;
            Assert.Equal(direct.Sample(p).Text, nullVia.Sample(p).Text);
            Assert.Equal(direct.Sample(p).Text, blankVia.Sample(p).Text);
        }
    }

    [Fact]
    public void Endpoints_survive_waypoints()
    {
        var lerp = new TextLerp("cat", "dog", Nav(), waypoints: new[] { "bag", "fog" });
        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("dog", lerp.Sample(1f).Text);
    }

    /// <summary>Every distinct text over a fine progress sweep, in order of first appearance.</summary>
    private static List<string> SampleAll(TextLerp lerp)
    {
        var seen = new List<string>();
        for (int i = 0; i <= 200; i++)
        {
            var text = lerp.Sample(i / 200f).Text;
            if (seen.Count == 0 || seen[^1] != text) seen.Add(text);
        }
        return seen;
    }
}
