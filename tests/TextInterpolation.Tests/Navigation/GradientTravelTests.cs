using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// TravelMode.Gradient (docs/DESIGN.md §6): the navigator draws the straight line between A and B
/// through an ICoordinateSpace's coordinates, projects every element onto it, and picks one
/// element per segment — so waypoints are ordered by true progress and span the whole journey.
/// </summary>
public class GradientTravelTests
{
    private static readonly NavigatorOptions Gradient = new(Mode: TravelMode.Gradient);

    // The arc's words sit closer together than meaning's default MinStep, so it allows any step.
    private static SpaceOptions[] Arc() => new[] { new SpaceOptions(ArcSpace(), MinStep: 0f) };

    // Words on the unit arc from "start" (1,0) to "end" (0,1), plus an off-path distractor.
    private static Semantic ArcSpace()
    {
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f });
        v.Add("early", "en", new[] { 0.95f, 0.31f });
        v.Add("middle", "en", new[] { 0.7071f, 0.7071f });
        v.Add("late", "en", new[] { 0.31f, 0.95f });
        v.Add("end", "en", new[] { 0f, 1f });
        v.Add("off", "en", new[] { -1f, 0f }); // projects outside the A→B span
        return new Semantic(v, buildIndex: false);
    }

    [Fact]
    public void Gradient_orders_waypoints_by_progress_and_spans_the_line()
    {
        var nav = new Navigator(Arc(), null, Gradient);

        var path = nav.Travel(Route.Between("start", "end")).ToList();

        Assert.Equal("start", path[0]);
        Assert.Equal("end", path[^1]);
        Assert.DoesNotContain("off", path);

        // The between-words appear, in true progress order.
        int early = path.IndexOf("early"), middle = path.IndexOf("middle"), late = path.IndexOf("late");
        Assert.True(early > 0 && middle > early && late > middle,
            $"expected early → middle → late in order, got: {string.Join(" → ", path)}");
    }

    [Fact]
    public void Gradient_leg_falls_back_to_walk_for_words_without_coordinates()
    {
        var nav = new Navigator(Arc(), null, Gradient);

        var path = nav.Travel(Route.Between("start", "unknown"));

        Assert.Equal("start", path[0]);
        Assert.Equal("unknown", path[^1]); // graceful arrival via the walk
    }

    [Fact]
    public void Where_no_space_has_coordinates_the_gradient_walks()
    {
        // Spelling has no coordinates: asking for a gradient there gives the walk.
        var spelling = RealData.Orthographic("en");
        Assert.Equal(
            new Navigator(spelling, new NavigatorOptions(Mode: TravelMode.Walk)).Travel(Route.Between("cat", "dog")),
            new Navigator(spelling, Gradient).Travel(Route.Between("cat", "dog")));
    }

    [Fact]
    public void Gradient_respects_waypoints()
    {
        var nav = new Navigator(Arc(), null, Gradient);

        var path = nav.Travel(Route.Via("start", new[] { "middle" }, "end"));

        Assert.Equal("start", path[0]);
        Assert.Contains("middle", path);
        Assert.Equal("end", path[^1]);
    }

    [Fact]
    public void Gradient_blend_still_completes_with_ordered_endpoints()
    {
        var semantic = ArcSpace();
        var nav = new Navigator(new[] { new SpaceOptions(semantic, 0.7f), new SpaceOptions(RealData.Orthographic("en"), 0.3f) }, null, Gradient);

        var path = nav.Travel(Route.Between("start", "end"));

        Assert.Equal("start", path[0]);
        Assert.Equal("end", path[^1]);
        Assert.True(path.Count >= 3, $"expected between-words, got: {string.Join(" → ", path)}");
    }

    [Fact]
    public void MinStep_skips_waypoints_too_close_to_the_previous_one()
    {
        // "early" sits very near "start"; a large-enough MinStep should skip it.
        var nav = new Navigator(new[] { new SpaceOptions(ArcSpace(), MinStep: 0.1f) }, null, Gradient);

        var path = nav.Travel(Route.Between("start", "end"));

        Assert.DoesNotContain("early", path);
        Assert.Equal("start", path[0]);
        Assert.Equal("end", path[^1]);
    }
}
