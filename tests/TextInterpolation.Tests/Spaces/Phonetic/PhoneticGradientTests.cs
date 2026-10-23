using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Phonetic as a coordinate space (ICoordinateSpace): sound gets Gradient travel. The
/// coordinates must agree with the phonetic distance — the same words near, the words between
/// two words between them — in every language, so a sound gradient morphs step by step. Runs on
/// the real pronunciation packs, measured against the exact distance.
/// </summary>
public class PhoneticGradientTests
{
    public static IEnumerable<object[]> Languages => RealData.Languages.Select(l => new object[] { l });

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

    [Theory]
    [MemberData(nameof(Languages))]
    public void The_coordinates_find_the_words_the_distance_finds(string lang)
    {
        // For words across the pack: of the 10 nearest in coordinates, how many are among the 10
        // nearest by the phonetic distance (ties count). Order-free bags of sound classes managed
        // about 0.2; the feature track at least a third.
        var words = RealData.Pronunciations(lang);
        var coordinates = words.Select(w => PhoneticCoordinate.Of(w.Sounds)).ToArray();
        var queries = Enumerable.Range(0, 100).Select(i => i * words.Length / 100).ToArray();
        var found = new double[queries.Length];
        Parallel.For(0, queries.Length, q =>
        {
            int self = queries[q];
            var distance = words.Select(w => PhoneticDistance.Between(words[self].Sounds, w.Sounds)).ToArray();
            var others = Enumerable.Range(0, words.Length).Where(j => j != self).ToArray();
            float tenth = others.Select(j => distance[j]).OrderBy(d => d).ElementAt(9);
            var nearest = others.OrderBy(j => Squared(coordinates[self], coordinates[j])).ThenBy(j => j).Take(10);
            found[q] = nearest.Count(j => distance[j] <= tenth) / 10.0;
        });
        Assert.True(found.Average() >= 0.33, $"{lang}: {found.Average():F3} of the coordinates' 10 nearest are among the 10 nearest sounds");
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Halfway_between_two_words_lies_a_word_between_them(string lang)
    {
        // Two words well apart in sound; the word nearest to the midpoint of their coordinates
        // must be nearer to each of them than they are to each other. A word sounding exactly
        // like either end sits on it, not between (fr armé/armer, vin/vain) — the gradient never
        // picks those, and neither does this.
        var words = RealData.Pronunciations(lang);
        var coordinates = words.Select(w => PhoneticCoordinate.Of(w.Sounds)).ToArray();
        var random = new Random(11);
        var pairs = new List<(int A, int B, float Apart)>();
        while (pairs.Count < 150)
        {
            int a = random.Next(words.Length), b = random.Next(words.Length);
            float apart = PhoneticDistance.Between(words[a].Sounds, words[b].Sounds);
            if (a != b && apart >= 0.5f && apart <= 0.9f) pairs.Add((a, b, apart));
        }
        var between = new bool[pairs.Count];
        Parallel.For(0, pairs.Count, p =>
        {
            var (a, b, apart) = pairs[p];
            var midpoint = coordinates[a].Zip(coordinates[b], (x, y) => (x + y) / 2).ToArray();
            int middle = Enumerable.Range(0, words.Length)
                .Where(j => Squared(coordinates[j], coordinates[a]) > 0 && Squared(coordinates[j], coordinates[b]) > 0)
                .MinBy(j => Squared(midpoint, coordinates[j]));
            between[p] = PhoneticDistance.Between(words[middle].Sounds, words[a].Sounds) < apart
                      && PhoneticDistance.Between(words[middle].Sounds, words[b].Sounds) < apart;
        });
        double share = between.Count(x => x) / (double)between.Length;
        Assert.True(share >= 0.8, $"{lang}: the midpoint's word lies between the two in {share:P0} of {pairs.Count} pairs");
    }

    [Fact]
    public void A_sound_gradient_morphs_in_even_steps()
    {
        // The largest step of a journey, as a share of the whole distance: a texture drift leaps
        // (about 0.9 — e.g. cat → backpack → packet → backwater → poppycock → boardwalk → dog),
        // a morph moves a sound or two at a time (cat → catch → gut → jut → jug → jog → dog).
        var space = RealData.LoadPhonetic("en");
        var navigator = new Navigator(new[] { new SpaceOptions(space, MaxSteps: 6, MinStep: 0f) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));
        var pairs = new[] { ("rain", "snow"), ("cat", "dog"), ("king", "queen"), ("day", "night"), ("love", "hate"),
            ("black", "white"), ("sun", "moon"), ("boat", "ship"), ("hand", "foot"), ("cold", "warm"),
            ("house", "home"), ("bread", "wine"), ("mouse", "horse"), ("fire", "water"), ("light", "dark"),
            ("word", "silence"), ("summer", "winter"), ("heart", "mind"), ("sea", "sky"), ("tree", "stone") };
        var shares = new List<double>();
        var journeys = new List<string>();
        foreach (var (from, to) in pairs)
        {
            var path = navigator.Travel(Route.Between(from, to));
            float largest = 0;
            for (int i = 0; i + 1 < path.Count; i++) largest = Math.Max(largest, space.Distance(path[i], path[i + 1]));
            shares.Add(largest / space.Distance(from, to));
            journeys.Add(string.Join(" → ", path));
        }
        Assert.True(shares.Average() <= 0.75,
            $"largest step {shares.Average():F2} of the whole distance on average:{Environment.NewLine}{string.Join(Environment.NewLine, journeys)}");
    }

    private static float Squared(float[] a, float[] b)
    {
        float sum = 0;
        for (int i = 0; i < a.Length; i++) { float d = a[i] - b[i]; sum += d * d; }
        return sum;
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
        var navigator = new Navigator(new[] { new SpaceOptions(space, MaxSteps: 6, MinStep: 0f) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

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
        var navigator = new Navigator(new[] { new SpaceOptions(space, MaxSteps: 5, MinStep: 0f) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

        var path = navigator.Travel(Route.Between("cat", "zarg"));
        Assert.Equal("cat", path[0]);
        Assert.Equal("zarg", path[^1]);
    }
}
