using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Phonetic as a coordinate space (ICoordinateSpace): sound gets Gradient travel.
/// Runs on the real English pronunciation file.
/// </summary>
public class PhoneticGradientTests
{
    [Fact]
    public void Phonetic_space_has_coordinates()
    {
        var space = RealData.LoadPhonetic("en");
        Assert.IsAssignableFrom<ICoordinateSpace>(space);
        Assert.Equal(PhoneticCoordinate.Dimensions, space.Dimensions);
        Assert.True(space.Elements.Count > 10_000, $"only {space.Elements.Count} words with coordinates");
    }

    [Fact]
    public void The_coordinates_hear_order_not_just_ingredients()
    {
        // /naɪt/ and /taɪn/ contain the same sounds in reverse; bag-of-classes coordinates call
        // them identical, the sequence-aware coordinates must not.
        var night = PhoneticCoordinate.Of("naɪt");
        var reversed = PhoneticCoordinate.Of("taɪn");
        var same = PhoneticCoordinate.Of("naɪt");

        Assert.Equal(night, same); // deterministic
        float apart = Euclidean(night, reversed);
        Assert.True(apart > 0.2f, $"reversed word should sit elsewhere in coordinates (distance {apart:F3})");

        // A rhyme (light /laɪt/) sits nearer to night than an unrelated word (fog /fɑɡ/).
        var light = PhoneticCoordinate.Of("laɪt");
        var fog = PhoneticCoordinate.Of("fɑɡ");
        Assert.True(Euclidean(night, light) < Euclidean(night, fog),
            "a rhyme should be nearer in coordinates than an unrelated word");
    }

    [Fact]
    public void Russian_phones_are_heard_not_skipped()
    {
        // ночь /notɕ/, щи /ɕːi/, мыл /mɨɫ/, мыть /mɨtʲ/ — the Russian inventory
        // (alveolo-palatals, ɨ, velarized l, palatalization) must produce real features.
        var notch = PhoneticCoordinate.Of("notɕ");
        Assert.True(notch.Sum() > 0, "Russian affricate word should get coordinates");

        var shchi = PhoneticCoordinate.Of("ɕːi");
        Assert.True(shchi.Sum() > 0, "ɕ should count as a fricative");

        var myl = PhoneticCoordinate.Of("mɨɫ");
        Assert.True(myl.Sum() > 0, "ɨ and ɫ should get coordinates");

        // Palatalization is a small difference, not a chasm and not junk:
        // мыть /mɨtʲ/ vs мыт /mɨt/ nearly identical; both far from /sok/.
        float soft = PhoneticDistance.Between("mɨtʲ", "mɨt");
        float far = PhoneticDistance.Between("mɨtʲ", "sok");
        Assert.True(soft < 0.15f, $"palatalization should be a small step, got {soft:F3}");
        Assert.True(soft < far, "palatalized pair must be closer than an unrelated word");
    }

    private static float Euclidean(float[] a, float[] b)
    {
        float sum = 0;
        for (int i = 0; i < a.Length; i++) { float d = a[i] - b[i]; sum += d * d; }
        return MathF.Sqrt(sum);
    }

    [Fact]
    public void Every_word_has_coordinates_data_words_and_unknown_words_alike()
    {
        var space = RealData.LoadPhonetic("en");
        Assert.Empty(space.LanguagesOf("zzyzx")); // precondition: not in the data

        var known = Assert.Single(space.CoordinatesOf("night"));
        var unknown = Assert.Single(space.CoordinatesOf("zzyzx")); // falls back to rules

        Assert.Equal(space.Dimensions, known.Length);
        Assert.Equal(space.Dimensions, unknown.Length);
        Assert.Empty(space.CoordinatesOf(""));
        Assert.Empty(space.CoordinatesOf("   "));
    }

    [Fact]
    public void Coordinates_agree_with_the_coordinate_index()
    {
        var space = RealData.LoadPhonetic("en");
        for (int i = 0; i < space.Elements.Count; i += space.Elements.Count / 500)
        {
            var byIndex = space.CoordinateAt(i);
            var byWord = Assert.Single(space.CoordinatesOf(space.Elements[i])); // one language: one reading each
            Assert.Equal(byIndex, byWord);
        }
    }

    [Fact]
    public void Gradient_travels_through_sound()
    {
        var space = RealData.LoadPhonetic("en");
        var navigator = new Navigator(space,
            new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 6, MinStep: 0f));

        var path = navigator.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"expected sound waypoints, got: {string.Join(" → ", path)}");
        // Every waypoint is a real loaded word (only loaded words are proposed).
        for (int i = 1; i < path.Count - 1; i++)
            Assert.Contains(path[i], space.Elements);
        // No repeats.
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Gradient_reaches_an_unknown_endpoint_through_its_fallback_coordinates()
    {
        // "zarg" is not in the data; the fallback transcription still gives it coordinates,
        // so the gradient must plan rather than throw or degenerate.
        var space = RealData.LoadPhonetic("en");
        Assert.Empty(space.LanguagesOf("zarg"));
        var navigator = new Navigator(space,
            new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 5, MinStep: 0f));

        var path = navigator.Travel(Route.Between("cat", "zarg"));
        Assert.Equal("cat", path[0]);
        Assert.Equal("zarg", path[^1]);
    }
}
