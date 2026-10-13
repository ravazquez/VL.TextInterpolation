using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// GlyphSpace (docs/DESIGN.md §2): the appearance sense. Visually-similar substitutions are
/// cheap, so it distinguishes look-alike words that spelling treats as equally distant.
/// </summary>
public class GlyphSpaceTests
{
    private static readonly string[] Ladder =
    {
        "cat", "cot", "cog", "dog", "cob", "bog", "dot", "car", "can", "cap", "bat",
    };

    [Fact]
    public void Glyph_similarity_treats_lookalikes_as_close_and_others_as_far()
    {
        Assert.Equal(0f, GlyphSimilarity.Distance('o', 'o'));
        Assert.Equal(0f, GlyphSimilarity.Distance('O', 'o'));      // case-insensitive
        Assert.True(GlyphSimilarity.Distance('o', '0') < 0.2f);    // homoglyph
        Assert.True(GlyphSimilarity.Distance('l', '1') < 0.2f);
        Assert.Equal(1f, GlyphSimilarity.Distance('o', 'w'));      // unrelated shapes
        Assert.Equal(GlyphSimilarity.Distance('b', 'd'), GlyphSimilarity.Distance('d', 'b')); // symmetric
    }

    [Fact]
    public void Glyph_sees_lookalikes_that_spelling_cannot()
    {
        var glyph = new GlyphSpace(new[] { "house" });
        var ortho = new OrthographicSpace(new[] { "house" });

        // To spelling, both are exactly one substitution away — indistinguishable.
        Assert.Equal(ortho.Distance("house", "mouse"), ortho.Distance("house", "h0use"));

        // To glyph, "h0use" looks like "house" but "mouse" does not.
        Assert.True(glyph.Distance("house", "h0use") < glyph.Distance("house", "mouse"));
    }

    [Fact]
    public void Glyph_space_lerps_through_a_dictionary()
    {
        var lerp = new TextLerp("cat", "dog", new Navigator(new GlyphSpace(Ladder)));
        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("dog", lerp.Sample(1f).Text);
        Assert.Equal(3, lerp.Sample(0.5f).Text.Length);
    }
}
