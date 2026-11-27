using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The payoff (docs/DESIGN.md §6): two spaces combined in one navigator. The key proof
/// is that the mixed distance is the weighted blend of the spaces — the spaces vote together
/// on each step, rather than running separately. Real data: the English pronunciation file,
/// and its vocabulary for spelling.
/// </summary>
public class DeepMixTests
{
    [Fact]
    public void Phonetic_distance_is_well_formed_and_meaningful()
    {
        var phonetic = RealData.LoadPhonetic("en", "de");

        Assert.Equal(0f, phonetic.Distance("night", "night"));
        Assert.InRange(phonetic.Distance("night", "love"), 0f, 1f);
        Assert.True(phonetic.Distance("night", "love") > 0f);

        // Sound similarity: the cognates night/nacht are closer than the unrelated night/love.
        Assert.True(phonetic.Distance("night", "nacht") < phonetic.Distance("night", "love"));
    }

    [Fact]
    public void Mixed_distance_is_the_weighted_blend_of_the_spaces()
    {
        var phonetic = RealData.LoadPhonetic("en");
        var ortho = new Orthographic(phonetic.Elements);

        float o = ortho.Distance("cat", "dog");
        float f = phonetic.Distance("cat", "dog");

        var even = new Navigator(new[] { new SpaceOptions(ortho, 1f), new SpaceOptions(phonetic, 1f) });
        Assert.True(Math.Abs(even.Distance("cat", "dog") - (o + f) / 2f) < 1e-4f);

        // At the extremes, a single space wins — that's the weight.
        var orthoOnly = new Navigator(new[] { new SpaceOptions(ortho, 1f), new SpaceOptions(phonetic, 0f) });
        var phoneticOnly = new Navigator(new[] { new SpaceOptions(ortho, 0f), new SpaceOptions(phonetic, 1f) });
        Assert.True(Math.Abs(orthoOnly.Distance("cat", "dog") - o) < 1e-4f);
        Assert.True(Math.Abs(phoneticOnly.Distance("cat", "dog") - f) < 1e-4f);
    }

    [Fact]
    public void A_space_at_weight_zero_changes_no_journey()
    {
        // Weight 0 means not at all: such a space offers a walk no words and sets none of its
        // steps, so the journey is the one the other space takes alone. Sound at 0 used to offer
        // its neighbors to a spelling walk (cat → cag → dag → dog instead of cat → cot → dot → dog),
        // and spelling at 0 lent a sound walk its longer reach.
        var sound = RealData.LoadPhonetic("en");
        var spelling = new Orthographic(RealData.Vocabulary("en"));
        foreach (var (from, to) in new[] { ("cat", "dog"), ("cold", "warm"), ("night", "day"), ("sea", "land") })
        {
            var route = Route.Between(from, to);
            Assert.Equal(
                new Navigator(spelling).Travel(route),
                new Navigator(new[] { new SpaceOptions(spelling), new SpaceOptions(sound, 0f) }).Travel(route));
            Assert.Equal(
                new Navigator(sound).Travel(route),
                new Navigator(new[] { new SpaceOptions(spelling, 0f), new SpaceOptions(sound) }).Travel(route));
        }
    }

    [Fact]
    public void A_mix_where_nothing_counts_goes_straight_to_its_goal()
    {
        // Every weight at 0, as a patch's sliders all pulled down: no error, and no space has a say,
        // so a journey takes no steps between, and a lerp swaps its words halfway.
        var sound = RealData.LoadPhonetic("en");
        var spelling = new Orthographic(RealData.Vocabulary("en"));
        var nothing = new Navigator(new[] { new SpaceOptions(spelling, 0f), new SpaceOptions(sound, 0f) });

        Assert.Equal(new[] { "cat", "dog" }, nothing.Travel(Route.Between("cat", "dog")));
        Assert.Equal(new[] { "cat", "bat", "dog" }, nothing.Travel(Route.Via("cat", new[] { "bat" }, "dog")));
        Assert.Equal(new[] { "cat" }, nothing.Travel(Route.Between("cat", "cat")));
        Assert.Equal(0f, nothing.Distance("cat", "cat"));
        Assert.Equal(1f, nothing.Distance("cat", "dog"));

        var lerp = new TextLerp("cold night", "warm day", nothing);
        Assert.Equal("cold night", lerp.Sample(0f).Text);
        Assert.Equal("warm day", lerp.Sample(1f).Text);
    }

    [Fact]
    public void Deep_mixed_journey_runs_end_to_end()
    {
        var phonetic = RealData.LoadPhonetic("en");
        var ortho = new Orthographic(phonetic.Elements);
        var nav = new Navigator(new[] { new SpaceOptions(ortho, 0.7f), new SpaceOptions(phonetic, 0.3f) });

        var path = nav.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 2);
    }
}
