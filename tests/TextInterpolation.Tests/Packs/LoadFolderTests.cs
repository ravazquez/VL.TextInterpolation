using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Tests.Packs;

/// <summary>
/// A Load given a folder loads every pack in it, not the credits files beside them, and its
/// Languages narrow what was loaded. On the real packs, which have their credits beside them.
/// </summary>
public sealed class LoadFolderTests : IDisposable
{
    private readonly string _empty = Path.Combine(Path.GetTempPath(), "VL.TextInterpolation.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_empty)) Directory.Delete(_empty, recursive: true);
    }

    private static string Folder(string kind)
    {
        var folder = Path.Combine(RealData.Processed, kind);
        RealData.Require(Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*.credits.txt").Any(), $"{kind} packs with credits not built");
        return folder;
    }

    [Fact]
    public void Semantic_loads_every_language_in_a_folder_and_Languages_narrow_it()
    {
        var all = Semantic.Load(Folder("semantic").P1());
        foreach (var language in RealData.Languages)
            Assert.Contains(all.Elements, word => all.LanguagesOf(word).Contains(language));

        var narrowed = Semantic.Load(Folder("semantic").P1(), new[] { "en", "es" });
        var files = Semantic.Load(new[] { RealData.SemanticPackPath("en"), RealData.SemanticPackPath("es") }.Ps());
        Assert.Equal(files.Elements.Order(StringComparer.Ordinal), narrowed.Elements.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Phonetic_loads_every_language_in_a_folder_and_Languages_narrow_it()
    {
        var all = Phonetic.Load(Folder("phonetic").P1());
        var files = Phonetic.Load(RealData.Languages.Select(RealData.PhoneticPackPath).ToArray().Ps());
        Assert.Equal(files.Elements.Order(StringComparer.Ordinal), all.Elements.Order(StringComparer.Ordinal));

        var narrowed = Phonetic.Load(Folder("phonetic").P1(), new[] { "en" });
        var one = Phonetic.Load(RealData.PhoneticPackPath("en").P1());
        Assert.Equal(one.Elements.Order(StringComparer.Ordinal), narrowed.Elements.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Load_Async_takes_a_folder_too()
    {
        using var node = new PhoneticLoadAsync();
        var paths = Folder("phonetic").P1();
        var languages = new[] { "de" };
        Phonetic? output = null;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (output is null && clock.Elapsed < TimeSpan.FromSeconds(60))
        {
            Thread.Sleep(5);
            node.Update(paths, languages, out output, out _, out _);
        }
        Assert.NotNull(output);
        Assert.Equal(RealData.LoadPhonetic("de").Elements.Count, output!.Elements.Count);
    }

    [Fact]
    public void Rarity_narrowed_to_a_language_judges_only_by_that_language()
    {
        var folder = Folder("rarity").P1();
        var everything = Rarity.Load(folder);
        var english = Rarity.Load(folder, languages: new[] { "en" });
        var noLanguages = Array.Empty<string>();

        // Spanish perro is everyday in the whole folder, and in no pack once narrowed to English.
        Assert.True(everything.Penalty("perro", noLanguages) < 0.9f);
        Assert.Equal(1f, english.Penalty("perro", noLanguages));

        var file = Rarity.Load(RealData.RarityPackPath("en").P1());
        Assert.Equal(file.Penalty("dog", noLanguages), english.Penalty("dog", noLanguages));
    }

    [Fact]
    public void Profanity_narrowed_to_a_language_holds_only_that_languages_words()
    {
        var folder = Folder("profanity").P1();
        Assert.True(Profanity.Load(folder).Holds("merde"));
        Assert.True(Profanity.Load(folder, new[] { "fr" }).Holds("merde"));
        Assert.False(Profanity.Load(folder, new[] { "es" }).Holds("merde"));
    }

    [Fact]
    public void A_folder_with_no_packs_says_so()
    {
        Directory.CreateDirectory(_empty);
        File.WriteAllText(Path.Combine(_empty, "en.credits.txt"), "only credits here");
        foreach (var load in new Action[]
        {
            () => Semantic.Load(_empty.P1()),
            () => Phonetic.Load(_empty.P1()),
            () => Rarity.Load(_empty.P1()),
            () => Profanity.Load(_empty.P1()),
        })
            Assert.Contains("No packs in the folder", Assert.Throws<FileNotFoundException>(load).Message);
    }

    [Fact]
    public void A_folder_not_built_yet_says_how_to_get_the_packs()
    {
        foreach (var load in new Action[]
        {
            () => Semantic.Load(_empty.P1()),
            () => Phonetic.Load(_empty.P1()),
            () => Rarity.Load(_empty.P1()),
            () => Profanity.Load(_empty.P1()),
        })
            Assert.Contains("PackBuilder", Assert.Throws<FileNotFoundException>(load).Message);
    }

    [Fact]
    public void A_folder_and_a_file_in_it_load_that_language_twice_and_are_refused()
    {
        var both = new VLPath[] { new(Folder("rarity")), new(RealData.RarityPackPath("en")) };
        Assert.Throws<InvalidDataException>(() => Rarity.Load(both));
    }
}
