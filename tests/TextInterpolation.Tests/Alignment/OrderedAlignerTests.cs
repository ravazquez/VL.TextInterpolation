using VL.TextInterpolation.Alignment;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for ordered alignment (docs/DESIGN.md §2): order preserved, count mismatches
/// become appear/disappear, similar units pair as lerps.
/// </summary>
public class OrderedAlignerTests
{
    private static string[] Units(params string[] w) => w;

    [Fact]
    public void GapCost_decides_between_pairing_and_appear_disappear()
    {
        // Default gap cost (1.0): pairing two different words (0.8) beats two gaps.
        var pairing = new OrderedAligner().Align(Units("aa"), Units("xx"));
        Assert.True(pairing.Single().IsPaired);

        // Cheap gaps (0.3): disappear + appear (0.6) beats pairing (0.8).
        var gappy = new OrderedAligner(gapCost: 0.3f).Align(Units("aa"), Units("xx"));
        Assert.Equal(2, gappy.Count);
        Assert.DoesNotContain(gappy, t => t.IsPaired);
    }

    [Fact]
    public void Equal_sequences_are_lerp_tracks_in_order()
    {
        var tracks = new OrderedAligner().Align(Units("the", "fox"), Units("the", "fox"));
        Assert.Equal(2, tracks.Count);
        Assert.All(tracks, t => Assert.True(t.IsPaired));
        Assert.Equal("the", tracks[0].Source);
        Assert.Equal("fox", tracks[1].Target);
    }

    [Fact]
    public void Differing_units_in_position_pair_as_a_lerp()
    {
        var tracks = new OrderedAligner().Align(Units("the", "quick", "fox"), Units("the", "slow", "fox"));
        Assert.Equal(3, tracks.Count);
        Assert.True(tracks[1].IsPaired);
        Assert.Equal("quick", tracks[1].Source);
        Assert.Equal("slow", tracks[1].Target);
    }

    [Fact]
    public void Extra_target_unit_appears()
    {
        var tracks = new OrderedAligner().Align(Units("a", "b"), Units("a", "b", "c"));
        Assert.Equal(3, tracks.Count);
        Assert.True(tracks[2].IsAppearing);
        Assert.Null(tracks[2].Source);
        Assert.Equal("c", tracks[2].Target);
    }

    [Fact]
    public void Removed_unit_disappears()
    {
        var tracks = new OrderedAligner().Align(Units("a", "b", "c"), Units("a", "c"));
        Assert.Contains(tracks, t => t.IsDisappearing && t.Source == "b");
        // order preserved: a then c still pair
        Assert.Equal("a", tracks[0].Source);
        Assert.Equal("c", tracks[^1].Target);
    }
}
