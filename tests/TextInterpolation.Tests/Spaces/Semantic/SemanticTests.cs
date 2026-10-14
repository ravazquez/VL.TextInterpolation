using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Semantic (docs/DESIGN.md §11): closeness by meaning via word embeddings. Real data: the
/// English semantic pack, and English with Spanish for languages.
/// </summary>
public class SemanticTests
{
    [Fact]
    public void Closer_in_meaning_is_smaller_distance()
    {
        var space = RealData.LoadSemantic("en");
        Assert.Equal(0f, space.Distance("cat", "cat"));
        Assert.True(space.Distance("cat", "dog") < space.Distance("cat", "car"));
        Assert.True(space.Distance("cat", "kitten") < space.Distance("cat", "dog"));
    }

    [Fact]
    public void Proposes_nearest_by_meaning()
    {
        var space = RealData.LoadSemantic("en");
        var nearest = space.Propose("cat", 5).ToList();

        Assert.Contains("kitten", nearest);  // closest in meaning to cat
        Assert.DoesNotContain("car", nearest);
        Assert.DoesNotContain("cat", nearest);
        for (int i = 1; i < nearest.Count; i++) // nearest first
            Assert.True(space.Distance("cat", nearest[i - 1]) <= space.Distance("cat", nearest[i]) + 1e-5f);
    }

    [Fact]
    public void Unknown_word_has_no_data()
    {
        var space = RealData.LoadSemantic("en");
        Assert.Empty(space.Propose("zzyzx", 5));   // no vector → can't propose
        Assert.Equal(1f, space.Distance("zzyzx", "cat"));
    }

    [Fact]
    public void Lerps_through_meaning_to_the_target()
    {
        var lerp = new TextLerp("cat", "car", new Navigator(RealData.LoadSemantic("en")));
        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("car", lerp.Sample(1f).Text);
    }

    [Fact]
    public void Lerp_over_a_language_aware_space_carries_per_word_languages()
    {
        var lerp = new TextLerp("cat", "perro", new Navigator(RealData.LoadSemantic("en", "es")));

        var start = lerp.Sample(0f).Get<LanguageResult>();
        Assert.NotNull(start);
        Assert.Equal("cat", start!.Words[0].Word);
        Assert.Contains("en", start.Words[0].Languages);

        // Whatever word is rendered mid-journey, its language rides along.
        var mid = lerp.Sample(0.5f).Get<LanguageResult>();
        Assert.NotNull(mid);
        Assert.NotEmpty(Assert.Single(mid!.Words).Languages);
    }
}
