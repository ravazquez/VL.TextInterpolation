using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The sound inventory (Phonemes) and the distance built on it: every sound the real packs
/// write is known, replacing one sound with another costs what their articulation says, and the
/// coordinates are scaled to agree with those costs.
/// </summary>
public class PhonemeTests
{
    public static IEnumerable<object[]> Languages => RealData.Languages.Select(l => new object[] { l });

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_sound_in_the_pack_is_known(string lang)
    {
        // A symbol the inventory does not know has no features: it would cost 1 against
        // everything and sit at zero in the coordinates.
        var unknown = RealData.Pronunciations(lang)
            .SelectMany(p => p.Sounds.Where(s => !s.IsConsonant && !s.IsVowel).Select(s => $"{s.Text} in {p.Word}"))
            .Take(10)
            .ToList();
        Assert.True(unknown.Count == 0, $"{lang}: unknown sounds: {string.Join(", ", unknown)}");
    }

    [Fact]
    public void Replacing_a_consonant_costs_what_its_articulation_says()
    {
        // b → p changes only voicing; b → m only the manner; b → s place, manner and voicing.
        float voicing = PhoneticDistance.Between("bæt", "pæt");
        float manner = PhoneticDistance.Between("bæt", "mæt");
        float everything = PhoneticDistance.Between("bæt", "sæt");
        Assert.True(0 < voicing && voicing < manner && manner < everything,
            $"bat→pat {voicing:F3}, bat→mat {manner:F3}, bat→sat {everything:F3}");
    }

    [Fact]
    public void Replacing_a_vowel_costs_what_its_articulation_says()
    {
        // ɪ → ɛ is a little lower, ɪ → æ lower still, ɪ → u crosses to the back and rounds.
        float near = PhoneticDistance.Between("bɪt", "bɛt");
        float lower = PhoneticDistance.Between("bɪt", "bæt");
        float back = PhoneticDistance.Between("bɪt", "but");
        Assert.True(0 < near && near < lower && lower < back,
            $"bit→bet {near:F3}, bit→bat {lower:F3}, bit→boot {back:F3}");
    }

    [Fact]
    public void Length_nasality_and_softness_are_small_real_differences()
    {
        // de Staat /ʃtaːt/ vs Stadt /ʃtat/; fr bon /bɔ̃/ vs beau /bo/; ru мать /matʲ/ vs мат /mat/:
        // each differs, and each by less than a change of vowel or consonant would.
        float length = PhoneticDistance.Between("ʃtaːt", "ʃtat");
        float otherVowel = PhoneticDistance.Between("ʃtat", "ʃtet");
        Assert.True(0 < length && length < otherVowel, $"Staat→Stadt {length:F3}, Stadt→/ʃtet/ {otherVowel:F3}");

        float nasal = PhoneticDistance.Between("bɔ̃", "bo");
        float open = PhoneticDistance.Between("bɔ̃", "ba");
        Assert.True(0 < nasal && nasal < open, $"bon→beau {nasal:F3}, bon→bas {open:F3}");

        float soft = PhoneticDistance.Between("matʲ", "mat");
        float otherConsonant = PhoneticDistance.Between("matʲ", "mak");
        Assert.True(0 < soft && soft < otherConsonant, $"мать→мат {soft:F3}, мать→мак {otherConsonant:F3}");
    }

    [Fact]
    public void A_nasal_vowel_is_one_sound_however_it_is_written()
    {
        // Portuguese sources write ã as one letter (U+00E3); others as a plus a combining tilde.
        string oneLetter = ((char)0x00E3).ToString(), withTilde = "a" + (char)0x0303;
        var precomposed = Assert.Single(Phonemes.Split(oneLetter));
        var combined = Assert.Single(Phonemes.Split(withTilde));
        Assert.Same(combined, precomposed);
        Assert.True(precomposed.Nasal);
        Assert.Equal(0f, PhoneticDistance.Between($"m{oneLetter}j", $"m{withTilde}j")); // pt mãe
    }

    [Fact]
    public void Single_sounds_sit_as_far_apart_as_replacing_one_with_the_other_costs()
    {
        // The coordinates' scale is fitted to the substitution costs: over every pair of sounds
        // in the inventory, the straight line between their coordinates ranks pairs the way the
        // costs do. (Unscaled features rank them at 0.6: place and voicing outweigh the
        // consonant/vowel divide.)
        var sounds = Phonemes.Inventory;
        var coordinates = sounds.Select(s => PhoneticCoordinate.Of(new[] { s })).ToArray();
        var costs = new List<float>();
        var lines = new List<float>();
        for (int i = 0; i < sounds.Count; i++)
            for (int j = i + 1; j < sounds.Count; j++)
            {
                costs.Add(PhoneticDistance.SubstitutionCost(sounds[i], sounds[j]));
                lines.Add(Straight(coordinates[i], coordinates[j]));
            }
        double agreement = Spearman(costs, lines);
        Assert.True(agreement >= 0.75, $"rank agreement {agreement:F3} over {costs.Count} pairs of sounds");
    }

    private static float Straight(float[] a, float[] b)
    {
        float sum = 0;
        for (int i = 0; i < a.Length; i++) { float d = a[i] - b[i]; sum += d * d; }
        return MathF.Sqrt(sum);
    }

    /// <summary>Spearman rank correlation: 1 = the same order, 0 = unrelated.</summary>
    internal static double Spearman(IReadOnlyList<float> x, IReadOnlyList<float> y)
    {
        var rx = Ranks(x);
        var ry = Ranks(y);
        double mx = rx.Average(), my = ry.Average(), sxy = 0, sxx = 0, syy = 0;
        for (int i = 0; i < rx.Length; i++)
        {
            sxy += (rx[i] - mx) * (ry[i] - my);
            sxx += (rx[i] - mx) * (rx[i] - mx);
            syy += (ry[i] - my) * (ry[i] - my);
        }
        return sxy / Math.Sqrt(sxx * syy);
    }

    private static double[] Ranks(IReadOnlyList<float> values)
    {
        var order = Enumerable.Range(0, values.Count).OrderBy(i => values[i]).ToArray();
        var ranks = new double[values.Count];
        for (int i = 0; i < order.Length;)
        {
            int j = i;
            while (j + 1 < order.Length && values[order[j + 1]] == values[order[i]]) j++;
            for (int k = i; k <= j; k++) ranks[order[k]] = (i + j) / 2.0; // ties share their average rank
            i = j + 1;
        }
        return ranks;
    }
}
