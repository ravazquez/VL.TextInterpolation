using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// A journey ends on its goal word, even one that starts at the goal's very point: words at
/// distance 0 (homophones, a translation, a change of case) are still two different words.
/// </summary>
public class ArrivalTests
{
    private static void AssertArrives(Navigator navigator, string from, string to)
    {
        Assert.True(navigator.Distance(from, to) <= 0.0001f, $"{from} and {to} should be at the same point");
        Assert.Equal(new[] { from, to }, navigator.Travel(Route.Between(from, to)));
        Assert.Equal(from, new TextLerp(from, to, navigator).Sample(0f).Text);
        Assert.Equal(to, new TextLerp(from, to, navigator).Sample(1f).Text);
    }

    [Theory]
    [InlineData("night", "knight")]
    [InlineData("rain", "reign")]
    [InlineData("see", "sea")]
    public void A_walk_between_homophones_arrives(string from, string to)
        => AssertArrives(new Navigator(RealData.LoadPhonetic("en")), from, to);

    [Fact]
    public void A_walk_between_translations_arrives()
        => AssertArrives(new Navigator(new[] { new SpaceOptions(RealData.LoadSemantic("en", "es"), Mode: new Walk()) }), "perro", "dog");

    [Fact]
    public void A_walk_that_only_changes_case_arrives()
        => AssertArrives(new Navigator(RealData.Orthographic("en")), "Night", "night");

    [Fact]
    public void A_homophone_in_a_sentence_arrives()
    {
        var lerp = new TextLerp("the night is long", "the knight is long", new Navigator(RealData.LoadPhonetic("en")));

        Assert.Equal("the knight is long", lerp.Sample(1f).Text);
    }

    [Fact]
    public void A_homophone_waypoint_is_passed()
    {
        var path = new Navigator(RealData.LoadPhonetic("en")).Travel(Route.Via("rain", new[] { "reign" }, "snow"));

        Assert.Equal(new[] { "rain", "reign" }, path.Take(2));
        Assert.Equal("snow", path[^1]);
    }

    [Fact]
    public void A_word_to_itself_is_a_journey_of_one_word()
        => Assert.Equal(new[] { "night" }, new Navigator(RealData.LoadPhonetic("en")).Travel(Route.Between("night", "night")));
}
