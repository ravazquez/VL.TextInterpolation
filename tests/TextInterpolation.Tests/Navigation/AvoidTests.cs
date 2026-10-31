using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// A navigator's Avoid (docs/DESIGN.md §3): words a journey never passes on the way — the
/// profane ones (<see cref="Profanity"/>) — in both travel modes, while a journey may still start
/// or end on one. A word is profane in its own language only. Built geometry; the real packs are
/// checked in ProfanityPackTests.
/// </summary>
public class AvoidTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("avoid-tests").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private Profanity Packs(params (string Language, string[] Words)[] packs)
    {
        var paths = new List<string>();
        foreach (var (language, words) in packs)
        {
            var path = Path.Combine(_folder, $"{language}-{Guid.NewGuid():N}.txt");
            File.WriteAllLines(path, words.Select(w => $"{w}\t{language}"));
            paths.Add(path);
        }
        return Profanity.Load(paths.ToArray().Ps());
    }

    // start → (one word halfway) → goal; the halfway word in the given language.
    private static Semantic OneWordBetween(string word, string language)
    {
        var v = new WordVectors();
        v.Add("début", "fr", new[] { 1f, 0f });
        v.Add(word, language, new[] { 0.7071f, 0.7071f });
        v.Add("fin", "fr", new[] { 0f, 1f });
        return new Semantic(v, buildIndex: false);
    }

    private static Navigator Through(ISpace space, TravelMode mode, Profanity? avoid = null)
        => new(new[] { new SpaceOptions(space, MinStep: 0f, Mode: mode) }, avoid: avoid);

    [Theory]
    [InlineData(TravelMode.Gradient)]
    [InlineData(TravelMode.Walk)]
    public void A_word_to_avoid_is_never_passed(TravelMode mode)
    {
        var space = OneWordBetween("merde", "fr");
        Assert.Equal(new[] { "début", "merde", "fin" }, Through(space, mode).Travel(Route.Between("début", "fin")));
        Assert.Equal(new[] { "début", "fin" }, Through(space, mode, Packs(("fr", new[] { "merde" }))).Travel(Route.Between("début", "fin")));
    }

    [Theory]
    [InlineData(TravelMode.Gradient)]
    [InlineData(TravelMode.Walk)]
    public void A_journey_still_takes_the_other_word_where_there_is_one(TravelMode mode)
    {
        // lune and merde sit at the same spot: only Avoid tells them apart.
        var v = new WordVectors();
        v.Add("début", "fr", new[] { 1f, 0f });
        v.Add("merde", "fr", new[] { 0.7071f, 0.7071f });
        v.Add("lune", "fr", new[] { 0.7071f, 0.7071f });
        v.Add("fin", "fr", new[] { 0f, 1f });
        var space = new Semantic(v, buildIndex: false);

        Assert.Equal(new[] { "début", "lune", "fin" },
            Through(space, mode, Packs(("fr", new[] { "merde" }))).Travel(Route.Between("début", "fin")));
    }

    [Theory]
    [InlineData(TravelMode.Gradient)]
    [InlineData(TravelMode.Walk)]
    public void A_journey_may_start_or_end_on_a_word_to_avoid(TravelMode mode)
    {
        var v = new WordVectors();
        v.Add("merde", "fr", new[] { 1f, 0f });
        v.Add("lune", "fr", new[] { 0.7071f, 0.7071f });
        v.Add("fin", "fr", new[] { 0f, 1f });
        var navigator = Through(new Semantic(v, buildIndex: false), mode, Packs(("fr", new[] { "merde" })));

        Assert.Equal(new[] { "merde", "lune", "fin" }, navigator.Travel(Route.Between("merde", "fin")));
        Assert.Equal(new[] { "fin", "lune", "merde" }, navigator.Travel(Route.Between("fin", "merde")));
    }

    [Fact]
    public void A_word_is_avoided_only_in_the_languages_it_is_profane_in()
    {
        // French con is profane; Spanish con ("with") is not.
        var french = Packs(("fr", new[] { "con" }));
        Assert.Equal(new[] { "début", "con", "fin" }, Through(OneWordBetween("con", "es"), TravelMode.Gradient, french).Travel(Route.Between("début", "fin")));
        Assert.Equal(new[] { "début", "fin" }, Through(OneWordBetween("con", "fr"), TravelMode.Gradient, french).Travel(Route.Between("début", "fin")));
    }

    [Fact]
    public void Where_no_space_knows_a_words_languages_every_loaded_list_counts()
    {
        // Spelling knows no languages: cot is avoided because one loaded list holds it.
        var spelling = new Orthographic(new[] { "cat", "cot", "cog", "dog", "cag" });
        var path = new Navigator(spelling, avoid: Packs(("en", new[] { "cot" }))).Travel(Route.Between("cat", "dog"));
        Assert.DoesNotContain("cot", path);
        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
    }

    [Fact]
    public void A_language_loaded_twice_or_a_pack_of_anything_else_is_refused()
    {
        Assert.Throws<InvalidDataException>(() => Packs(("fr", new[] { "merde" }), ("fr", new[] { "con" })));
        var notAPack = Path.Combine(_folder, "words.txt");
        File.WriteAllLines(notAPack, new[] { "merde" });
        Assert.Throws<InvalidDataException>(() => Profanity.Load(notAPack.P1()));
        Assert.Throws<FileNotFoundException>(() => Profanity.Load(Path.Combine(_folder, "missing.txt").P1()));
    }
}
