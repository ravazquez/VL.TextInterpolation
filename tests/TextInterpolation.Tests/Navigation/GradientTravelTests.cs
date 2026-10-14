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
        var nav = new Navigator(ArcSpace(), Gradient);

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
        var nav = new Navigator(ArcSpace(), Gradient);

        var path = nav.Travel(Route.Between("start", "unknown"));

        Assert.Equal("start", path[0]);
        Assert.Equal("unknown", path[^1]); // graceful arrival via the walk
    }

    [Fact]
    public void Gradient_mode_requires_a_coordinate_space()
    {
        var ortho = new Orthographic(new[] { "cat", "cot", "dog" });

        Assert.Throws<ArgumentException>(() => new Navigator(ortho, Gradient));
    }

    [Fact]
    public void Gradient_respects_waypoints()
    {
        var nav = new Navigator(ArcSpace(), Gradient);

        var path = nav.Travel(Route.Via("start", new[] { "middle" }, "end"));

        Assert.Equal("start", path[0]);
        Assert.Contains("middle", path);
        Assert.Equal("end", path[^1]);
    }

    [Fact]
    public void Gradient_blend_still_completes_with_ordered_endpoints()
    {
        var semantic = ArcSpace();
        var ortho = new Orthographic(new[] { "start", "early", "middle", "late", "end" });
        var nav = new Navigator(
            new ISpace[] { semantic, ortho }, new[] { 0.7f, 0.3f }, Gradient);

        var path = nav.Travel(Route.Between("start", "end"));

        Assert.Equal("start", path[0]);
        Assert.Equal("end", path[^1]);
        Assert.True(path.Count >= 3, $"expected between-words, got: {string.Join(" → ", path)}");
    }

    [Fact]
    public void MinStep_skips_waypoints_too_close_to_the_previous_one()
    {
        // "early" sits very near "start"; a large-enough MinStep should skip it.
        var nav = new Navigator(ArcSpace(), Gradient with { MinStep = 0.1f });

        var path = nav.Travel(Route.Between("start", "end"));

        Assert.DoesNotContain("early", path);
        Assert.Equal("start", path[0]);
        Assert.Equal("end", path[^1]);
    }
}
