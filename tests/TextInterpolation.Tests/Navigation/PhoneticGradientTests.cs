using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// PhoneticSpace as a charted space (ICoordinateSpace): sound gets Gradient travel.
/// Runs on the mini IPA fixture (TestSetup points the default data there).
/// </summary>
public class PhoneticGradientTests
{
    [Fact]
    public void Phonetic_space_is_charted()
    {
        var space = new PhoneticSpace();
        Assert.IsAssignableFrom<ICoordinateSpace>(space);
        Assert.Equal(VL.TextInterpolation.Phonetics.PhoneticCoordinate.Dimensions, space.Dimensions);
        Assert.True(space.Elements.Count > 0, "fixture data should chart some words");
    }

    [Fact]
    public void The_chart_hears_order_not_just_ingredients()
    {
        // /naɪt/ and /taɪn/ contain the same sounds in reverse; a bag-of-classes chart calls
        // them identical, the sequence-aware chart must not.
        var night = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("naɪt");
        var reversed = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("taɪn");
        var same = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("naɪt");

        Assert.Equal(night, same); // deterministic
        float apart = Euclidean(night, reversed);
        Assert.True(apart > 0.2f, $"reversed word should sit elsewhere on the chart (distance {apart:F3})");

        // A rhyme (light /laɪt/) sits nearer to night than an unrelated word (fog /fɑɡ/).
        var light = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("laɪt");
        var fog = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("fɑɡ");
        Assert.True(Euclidean(night, light) < Euclidean(night, fog),
            "a rhyme should be nearer on the chart than an unrelated word");
    }

    [Fact]
    public void Russian_phones_are_heard_not_skipped()
    {
        // ночь /notɕ/, щи /ɕːi/, мыл /mɨɫ/, мыть /mɨtʲ/ — the Russian inventory
        // (alveolo-palatals, ɨ, velarized l, palatalization) must produce real features.
        var notch = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("notɕ");
        Assert.True(notch.Sum() > 0, "Russian affricate word should chart");

        var shchi = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("ɕːi");
        Assert.True(shchi.Sum() > 0, "ɕ should count as a fricative");

        var myl = VL.TextInterpolation.Phonetics.PhoneticCoordinate.Of("mɨɫ");
        Assert.True(myl.Sum() > 0, "ɨ and ɫ should chart");

        // Palatalization is a small difference, not a chasm and not junk:
        // мыть /mɨtʲ/ vs мыт /mɨt/ nearly identical; both far from /sok/.
        float soft = VL.TextInterpolation.Phonetics.PhoneticDistance.Calculate("mɨtʲ", "mɨt");
        float far = VL.TextInterpolation.Phonetics.PhoneticDistance.Calculate("mɨtʲ", "sok");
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
    public void The_chart_is_total_data_words_and_unknown_words_alike()
    {
        var space = new PhoneticSpace();

        var known = space.CoordinateOf("night");     // in the fixture
        var unknown = space.CoordinateOf("zzyzx");   // certainly not — falls back to rules

        Assert.NotNull(known);
        Assert.NotNull(unknown);
        Assert.Equal(space.Dimensions, known!.Length);
        Assert.Equal(space.Dimensions, unknown!.Length);
        Assert.Null(space.CoordinateOf(""));
        Assert.Null(space.CoordinateOf("   "));
    }

    [Fact]
    public void Coordinates_agree_with_the_chart_index()
    {
        var space = new PhoneticSpace();
        for (int i = 0; i < space.Elements.Count; i += 7)
        {
            var byIndex = space.CoordinateAt(i);
            var byWord = space.CoordinateOf(space.Elements[i]);
            Assert.Equal(byIndex, byWord);
        }
    }

    [Fact]
    public void Gradient_travels_through_sound()
    {
        // cat /kæt/ → dog /dɔɡ/ across the fixture's ladder of short words.
        var space = new PhoneticSpace();
        var navigator = new Navigator(space,
            new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 6, MinStep: 0f));

        var path = navigator.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"expected sound waypoints, got: {string.Join(" → ", path)}");
        // Every waypoint is a real fixture word (the chart only contains data words).
        for (int i = 1; i < path.Count - 1; i++)
            Assert.Contains(path[i], space.Elements);
        // No repeats.
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [SkippableFact]
    public void Load_with_a_vocabulary_restricts_the_chart_to_curated_words()
    {
        var fixture = Path.Combine(AppContext.BaseDirectory, "Resources", "ipa-mini");
        Skip.IfNot(Directory.Exists(fixture), "mini IPA fixture not present");

        var curated = PhoneticSpace.Load(fixture.P(), new[] { "cat", "dog", "cot", "cog" });

        Assert.Equal(4, curated.Elements.Count);
        Assert.Contains("cat", curated.Elements);
        Assert.DoesNotContain("night", curated.Elements); // in the data, not in the vocabulary
        // Curated space still proposes only curated words.
        Assert.All(curated.Propose("cat", 10), w => Assert.Contains(w, curated.Elements));
    }

    [Fact]
    public void Gradient_reaches_an_uncharted_endpoint_via_the_total_chart()
    {
        // "mog" is not in the fixture; the fallback transcription still charts it,
        // so the gradient must plan rather than throw or degenerate.
        var space = new PhoneticSpace();
        var navigator = new Navigator(space,
            new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 5, MinStep: 0f));

        var path = navigator.Travel(Route.Between("cat", "mog"));
        Assert.Equal("cat", path[0]);
        Assert.Equal("mog", path[^1]);
    }
}
