using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Language parity: EVERY language has the same features — one semantic pack and one
/// pronunciation file, each provably alive and tagged with its language. One semantic test
/// and one phonetic test per language, asserting the same things; a language failing here
/// is not a supported language.
/// </summary>
public class LanguageParityTests
{
    private static string Pack(string lang) => RealData.SemanticPackPath(lang);

    public static IEnumerable<object[]> Languages => RealData.Languages.Select(l => new object[] { l });

    [Theory]
    [MemberData(nameof(Languages))]
    public void Semantic_module_is_complete(string lang)
    {
        RealData.Require(File.Exists(Pack(lang)), $"{lang}.sempack not built (see docs/DATA.md)");
        var space = Semantic.Load(Pack(lang).P1());

        // Substantial curated vocabulary…
        Assert.True(space.Elements.Count >= 5000,
            $"{lang}: only {space.Elements.Count} words — module incomplete");

        // …every word tagged exactly this language…
        int step = Math.Max(1, space.Elements.Count / 200);
        for (int i = 0; i < space.Elements.Count; i += step)
            Assert.Equal(lang, Assert.Single(space.LanguagesOf(space.Elements[i])));

        // …meaning is alive (neighbors exist)…
        Assert.Contains(space.Elements.Take(50), w => space.Propose(w, 5).Any());

        // …and a journey runs, all within this language.
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0.15f, MaxSteps: 6) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));
        var path = nav.Travel(Route.Between(space.Elements[0], space.Elements[space.Elements.Count / 2]));
        Assert.Equal(space.Elements[0], path[0]);
        foreach (var word in path)
            Assert.Equal(lang, Assert.Single(space.LanguagesOf(word)));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Phonetic_module_is_complete(string lang)
    {
        var space = RealData.LoadPhonetic(lang);

        // Substantial curated vocabulary…
        Assert.True(space.Elements.Count >= 5000,
            $"{lang}: only {space.Elements.Count} words have pronunciations — module incomplete");

        // …every word tagged exactly this language…
        int step = Math.Max(1, space.Elements.Count / 200);
        for (int i = 0; i < space.Elements.Count; i += step)
            Assert.Equal(lang, Assert.Single(space.LanguagesOf(space.Elements[i])));

        // …sound is alive (neighbors exist, distances are sane)…
        string? proposer = space.Elements.Take(50).FirstOrDefault(w => space.Propose(w, 5).Any());
        Assert.True(proposer is not null, $"{lang}: no word among the first 50 has a sound neighbor");
        Assert.InRange(space.Distance(proposer!, space.Propose(proposer!, 1).First()), 0f, 0.99f);

        // …and a journey runs, all within this language.
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0f, MaxSteps: 6) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));
        var path = nav.Travel(Route.Between(space.Elements[0], space.Elements[space.Elements.Count / 2]));
        Assert.Equal(space.Elements[0], path[0]);
        foreach (var word in path)
            Assert.Equal(lang, Assert.Single(space.LanguagesOf(word)));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Rarity_pack_is_complete(string lang)
    {
        RealData.Require(File.Exists(RealData.RarityPackPath(lang)), $"{lang} rarity pack not built (see docs/DATA.md)");
        var lines = File.ReadLines(RealData.RarityPackPath(lang)).ToList();
        Assert.True(lines.Count >= 20_000, $"{lang}: only {lines.Count} ranked words");
        Assert.All(lines.Take(200), line => Assert.EndsWith("\t" + lang, line)); // every line names its language

        var everyday = Rarity.Load(RealData.RarityPackPath(lang).P1(), 0f);
        var mostCommon = lines[0].Split('\t')[0];
        var rarest = lines[^1].Split('\t')[0];
        Assert.Equal(0f, everyday.Penalty(mostCommon, new[] { lang }));
        Assert.True(everyday.Penalty(rarest, new[] { lang }) > 0.95f);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Ordinal_alphabet_is_complete(string lang)
    {
        var alphabet = Ordinal.Alphabet(lang);
        var letters = lang == "ru" ? "абвгдеёжзийклмнопрстуфхцчшщъыьэюя" : "abcdefghijklmnopqrstuvwxyz";
        foreach (var letter in letters)
            Assert.NotEmpty(alphabet.Propose(letter.ToString(), 1)); // every basic letter of the language moves
    }
}
