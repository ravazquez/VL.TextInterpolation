using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Visual (docs/DESIGN.md §2): closeness by look. Visually-similar substitutions are
/// cheap, so it distinguishes look-alike words that spelling treats as equally distant.
/// </summary>
public class VisualTests
{
    private static readonly string[] Ladder =
    {
        "cat", "cot", "cog", "dog", "cob", "bog", "dot", "car", "can", "cap", "bat",
    };

    [Fact]
    public void Visual_distance_treats_lookalikes_as_close_and_others_as_far()
    {
        Assert.Equal(0f, VisualDistance.Between('o', 'o'));
        Assert.Equal(0f, VisualDistance.Between('O', 'o'));      // case-insensitive
        Assert.True(VisualDistance.Between('o', '0') < 0.2f);    // homoglyph
        Assert.True(VisualDistance.Between('l', '1') < 0.2f);
        Assert.Equal(1f, VisualDistance.Between('o', 'w'));      // unrelated shapes
        Assert.Equal(VisualDistance.Between('b', 'd'), VisualDistance.Between('d', 'b')); // symmetric
    }

    [Fact]
    public void Visual_sees_lookalikes_that_spelling_cannot()
    {
        var visual = new Visual(new[] { "house" });
        var ortho = new Orthographic(new[] { "house" });

        // To spelling, both are exactly one substitution away — indistinguishable.
        Assert.Equal(ortho.Distance("house", "mouse"), ortho.Distance("house", "h0use"));

        // To Visual, "h0use" looks like "house" but "mouse" does not.
        Assert.True(visual.Distance("house", "h0use") < visual.Distance("house", "mouse"));
    }

    [Fact]
    public void Visual_lerps_through_a_vocabulary()
    {
        var lerp = new TextLerp("cat", "dog", new Navigator(new Visual(Ladder)));
        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("dog", lerp.Sample(1f).Text);
        Assert.Equal(3, lerp.Sample(0.5f).Text.Length);
    }
}
