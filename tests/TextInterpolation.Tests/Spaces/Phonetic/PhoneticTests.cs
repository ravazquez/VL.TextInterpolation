using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The phonetic space mirrors the semantic one: per-language files combined symmetrically. A
/// word is a (spelling, language) pair — a shared spelling keeps every reading, load order
/// never matters, and loading is explicit and fails loudly. Real pronunciation files only.
/// </summary>
public class PhoneticTests
{
    private static readonly string[] EnFr = { RealData.PhoneticPackPath("en"), RealData.PhoneticPackPath("fr") };

    [Fact]
    public void A_shared_spelling_keeps_every_reading()
    {
        var space = RealData.LoadPhonetic("en", "fr");

        // English pain /peɪn/ and French pain /pɛ̃/: both readings, both languages.
        Assert.Equal(new[] { "en", "fr" }, space.LanguagesOf("pain").OrderBy(l => l, StringComparer.Ordinal));
        Assert.Equal(2, space.CoordinatesOf("pain").Count);
        Assert.Equal(2, space.Elements.Count(w => w == "pain")); // one coordinate entry per reading

        Assert.Equal(new[] { "en" }, space.LanguagesOf("night"));
        Assert.Equal(new[] { "fr" }, space.LanguagesOf("nuit"));
        Assert.Empty(space.LanguagesOf("zzyzx"));
    }

    [Fact]
    public void A_shared_spelling_engages_the_reading_that_fits()
    {
        // French pain and pin are homophones (/pɛ̃/); in English they are not (/peɪn/, /pɪn/).
        var english = RealData.LoadPhonetic("en");
        var both = RealData.LoadPhonetic("en", "fr");

        Assert.True(english.Distance("pain", "pin") > 0.1f,
            $"English pain/pin should differ, got {english.Distance("pain", "pin"):F3}");
        Assert.True(both.Distance("pain", "pin") < 0.01f,
            $"with French loaded, the homophone readings meet, got {both.Distance("pain", "pin"):F3}");
        // …and the English reading still answers English rhymes.
        Assert.True(both.Distance("pain", "pane") < 0.01f);
    }

    public static IEnumerable<object[]> Languages => RealData.Languages.Select(l => new object[] { l });

    [Theory]
    [MemberData(nameof(Languages))]
    public void Proposals_are_the_truly_nearest_sounds(string lang)
    {
        // What a walk steps through: of a word's 24 proposals, how many are among its 24 nearest
        // by the exact phonetic distance over the whole pack (ties count). Candidates found by
        // shared letters, capped in alphabetical order, managed two thirds.
        var space = RealData.LoadPhonetic(lang);
        var words = RealData.Pronunciations(lang);
        var soundsOf = words.ToDictionary(w => w.Word, w => w.Sounds, StringComparer.OrdinalIgnoreCase);
        var found = new double[50];
        Parallel.For(0, found.Length, q =>
        {
            var (word, sounds) = words[q * words.Length / found.Length];
            float twentyFourth = words.Where(w => w.Word != word)
                .Select(w => PhoneticDistance.Between(sounds, w.Sounds)).OrderBy(d => d).ElementAt(23);
            found[q] = space.Propose(word, 24).Count(p => PhoneticDistance.Between(sounds, soundsOf[p]) <= twentyFourth) / 24.0;
        });
        Assert.True(found.Average() >= 0.9, $"{lang}: {found.Average():P1} of the proposals are among the 24 nearest sounds");
    }

    [Fact]
    public void A_homograph_is_proposed_once()
    {
        var space = RealData.LoadPhonetic("en", "fr");
        foreach (var probe in new[] { "pin", "bain", "night" })
        {
            var proposals = space.Propose(probe, 40).ToList();
            Assert.Equal(proposals.Count, proposals.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void Load_order_never_changes_the_space()
    {
        foreach (var file in EnFr) RealData.Require(File.Exists(file), $"{Path.GetFileName(file)} not built");
        var forward = Phonetic.Load(EnFr.Ps());
        var reversed = Phonetic.Load(EnFr.Reverse().ToArray().Ps());

        Assert.Equal(forward.Elements, reversed.Elements);
        foreach (var probe in new[] { "pain", "night", "nuit", "rouge" })
        {
            Assert.Equal(forward.LanguagesOf(probe), reversed.LanguagesOf(probe));
            Assert.Equal(forward.Propose(probe, 12), reversed.Propose(probe, 12));
        }

        foreach (var mode in new[] { TravelMode.Gradient, TravelMode.Walk })
        {
            var options = new NavigatorOptions(Mode: mode);
            foreach (var (from, to) in new[] { ("pain", "night"), ("nuit", "light") })
                Assert.Equal(
                    new Navigator(new[] { new SpaceOptions(forward, MinStep: 0.02f, MaxSteps: 6) }, null, options).Travel(Route.Between(from, to)),
                    new Navigator(new[] { new SpaceOptions(reversed, MinStep: 0.02f, MaxSteps: 6) }, null, options).Travel(Route.Between(from, to)));
        }
    }

    [Fact]
    public void Languages_select_exactly_what_is_engaged()
    {
        foreach (var file in EnFr) RealData.Require(File.Exists(file), $"{Path.GetFileName(file)} not built");
        var french = Phonetic.Load(EnFr.Ps(), languages: new[] { "fr" });

        Assert.All(french.Elements.Where((_, i) => i % 97 == 0),
            w => Assert.Equal(new[] { "fr" }, french.LanguagesOf(w)));
        Assert.Equal(new[] { "fr" }, french.LanguagesOf("pain"));
        Assert.Empty(french.LanguagesOf("night"));
        Assert.All(french.Propose("pain", 20), w => Assert.Contains("fr", french.LanguagesOf(w)));
    }

    [Fact]
    public void Loading_the_same_language_twice_is_refused()
    {
        var en = RealData.PhoneticPackPath("en");
        RealData.Require(File.Exists(en), "en.txt not built");
        Assert.Throws<InvalidDataException>(() => Phonetic.Load(new[] { en, en }.Ps()));
    }

    [Fact]
    public void Loading_fails_loudly_on_a_missing_or_unprocessed_file()
    {
        Assert.Throws<ArgumentException>(() => Phonetic.Load(Array.Empty<string>().Ps()));
        Assert.Throws<FileNotFoundException>(() =>
            Phonetic.Load(Path.Combine(RealData.Processed, "phonetic", "xx.txt").P1()));

        // A raw source is not a runtime file: it must be built by PackBuilder first.
        var raw = Path.Combine(RealData.Sources, "ipa-dict", "en_US.txt");
        RealData.Require(File.Exists(raw), "ipa-dict en_US.txt source not downloaded");
        Assert.Throws<InvalidDataException>(() => Phonetic.Load(raw.P1()));
    }

    [Fact]
    public void A_lerp_reports_languages_from_every_language_aware_space()
    {
        // Sound alone is language-aware: night (en) → nuit (fr) carries both languages.
        var space = RealData.LoadPhonetic("en", "fr");
        var lerp = new TextLerp("night", "nuit", new Navigator(new[] { new SpaceOptions(space, MinStep: 0.02f, MaxSteps: 6) }, null, new NavigatorOptions(Mode: TravelMode.Walk)));

        Assert.Equal(new[] { "en" }, Assert.Single(lerp.Sample(0f).Elements).Languages);
        Assert.Equal(new[] { "fr" }, Assert.Single(lerp.Sample(1f).Elements).Languages);
    }
}
