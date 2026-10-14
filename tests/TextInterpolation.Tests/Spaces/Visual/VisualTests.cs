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

    public static IEnumerable<object[]> Languages =>
        new[] { "en", "es", "de", "fr", "it", "ru", "pt" }.Select(l => new object[] { l });

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_languages_marked_letters_look_like_their_base(string language)
    {
        var letters = Alphabets.Of(language);
        foreach (var letter in letters)
        {
            var decomposed = letter.ToString().Normalize(System.Text.NormalizationForm.FormD);
            if (decomposed.Length < 2 || !letters.Contains(decomposed[0])) continue; // not a marked letter
            Assert.True(VisualDistance.Between(letter, decomposed[0]) < 0.2f, $"{letter} should look like {decomposed[0]}");
        }
    }

    [Fact]
    public void Script_twins_look_the_same()
    {
        Assert.True(VisualDistance.Between('а', 'a') < 0.1f); // Cyrillic а, Latin a
        Assert.True(VisualDistance.Between('р', 'p') < 0.1f);
        Assert.True(VisualDistance.Between('Е', 'e') < 0.1f); // case-insensitive across scripts too
        Assert.Equal(VisualDistance.Between('o', 'c'), VisualDistance.Between('о', 'с')); // twins share their look-alikes
        Assert.True(new Visual(new[] { "cop" }).Distance("cop", "сор") < 0.1f); // "сор" is Cyrillic
    }

    [Fact]
    public void Cyrillic_has_its_own_lookalikes()
    {
        Assert.True(VisualDistance.Between('ш', 'щ') < 0.3f);
        Assert.True(VisualDistance.Between('ь', 'ъ') < 0.3f);
        Assert.True(VisualDistance.Between('з', '3') < 0.3f);
        var visual = new Visual(new[] { "щит" });
        Assert.True(visual.Distance("щит", "шит") < visual.Distance("щит", "кит"));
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
