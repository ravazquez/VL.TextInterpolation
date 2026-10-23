using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The payoff (docs/DESIGN.md §5–6): two spaces combined in one navigator. The key proof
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
