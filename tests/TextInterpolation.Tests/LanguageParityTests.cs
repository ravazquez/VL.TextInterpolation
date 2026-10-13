using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Language parity: EVERY language has the same features — one semantic module and one
/// phonetic file, each provably alive. One semantic test and one phonetic test per
/// language; a language failing here is not a supported language.
/// </summary>
public class LanguageParityTests
{
    private static readonly string DataDir = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data", "processed");

    private static string Pack(string lang) => Path.Combine(DataDir, "numberbatch", $"{lang}.sempack");
    private static string IpaDir => Path.Combine(DataDir, "ipa-dict");

    public static IEnumerable<object[]> Languages =>
        new[] { "en", "es", "de", "fr", "it", "ru", "pt" }.Select(l => new object[] { l });

    [Theory]
    [MemberData(nameof(Languages))]
    public void Semantic_module_is_complete(string lang)
    {
        RealData.Require(File.Exists(Pack(lang)), $"{lang}.sempack not built (see docs/DATA.md)");
        var space = SemanticSpace.Load(Pack(lang).P1());

        // Substantial curated vocabulary…
        Assert.True(space.Elements.Count >= 5000,
            $"{lang}: only {space.Elements.Count} words — module incomplete");

        // …every word tagged exactly this language…
        int step = Math.Max(1, space.Elements.Count / 200);
        for (int i = 0; i < space.Elements.Count; i += step)
            Assert.Equal(lang, Assert.Single(space.LanguagesOf(space.Elements[i])));

        // …meaning is alive (neighbours exist)…
        Assert.Contains(space.Elements.Take(50), w => space.Propose(w, 5).Any());

        // …and a journey runs, all within this language.
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 6));
        var path = nav.Travel(Route.Between(space.Elements[0], space.Elements[space.Elements.Count / 2]));
        Assert.Equal(space.Elements[0], path[0]);
        foreach (var word in path)
            Assert.Equal(lang, Assert.Single(space.LanguagesOf(word)));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Phonetic_module_is_complete(string lang)
    {
        RealData.Require(File.Exists(Pack(lang)), $"{lang}.sempack not built (see docs/DATA.md)");
        RealData.Require(File.Exists(Path.Combine(IpaDir, $"{lang}.txt")), $"{lang}.txt IPA data missing (see docs/DATA.md)");

        var pack = SemanticSpace.Load(Pack(lang).P1());
        var sound = PhoneticSpace.Load(IpaDir.P(), pack.Vectors.Words, files: new[] { $"{lang}.txt" });

        // The curated sound vocabulary is substantial (pack ∩ pronunciations)…
        Assert.True(sound.Elements.Count >= 1000,
            $"{lang}: only {sound.Elements.Count} words have pronunciations — module incomplete");

        // …sound is alive: neighbours exist and distances are sane.
        string? proposer = sound.Elements.Take(50).FirstOrDefault(w => sound.Propose(w, 5).Any());
        Assert.True(proposer is not null, $"{lang}: no word among the first 50 has a sound neighbour");
        var neighbour = sound.Propose(proposer!, 1).First();
        Assert.InRange(sound.Distance(proposer!, neighbour), 0f, 0.99f);
    }
}
