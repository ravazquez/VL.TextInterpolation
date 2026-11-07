using VL.TextInterpolation.Packs;
using Xunit;

namespace VL.TextInterpolation.Tests.Packs;

/// <summary>Which sources a build needs: each language comes with every feature, and English comes along.</summary>
public class SourceCatalogTests
{
    [Fact]
    public void It_covers_every_supported_language()
        => Assert.Equal(RealData.Languages.Order(), SourceCatalog.Languages.Order());

    [Fact]
    public void One_language_needs_its_own_sources_and_Englishs_curation_but_not_Englishs_sound()
    {
        var files = SourceCatalog.For(new[] { "de" }).Select(s => s.File).ToArray();
        Assert.Equal(new[]
        {
            "sources/numberbatch/numberbatch-19.08.txt.gz",
            "sources/wiktionary/en/raw-wiktextract-data.jsonl.gz",
            "sources/wiktionary/de/raw-wiktextract-data.jsonl.gz",
            "sources/wordlists/en_50k.txt",
            "sources/wordlists/de_50k.txt",
            "sources/lemmas/lemmatization-en.txt",
            "sources/lemmas/lemmatization-de.txt",
            "sources/ipa-dict/de.txt",
            "sources/leipzig/eng_news_2023_1M.tar.gz", // German capitalizes every noun: no corpus of its own
        }, files);
    }

    [Theory]
    [MemberData(nameof(EveryLanguage))]
    public void Every_language_has_a_source_of_each_kind(string language)
    {
        var sources = SourceCatalog.For(new[] { language });
        Assert.Contains(sources, s => s.File.StartsWith("sources/numberbatch/", StringComparison.Ordinal));
        Assert.Contains(sources, s => s.File == $"sources/wiktionary/{language}/raw-wiktextract-data.jsonl.gz");
        Assert.Contains(sources, s => s.File == $"sources/wordlists/{language}_50k.txt");
        Assert.Contains(sources, s => s.File == $"sources/lemmas/lemmatization-{language}.txt");
        Assert.Contains(sources, s => s.UsedFor == $"{SourceCatalog.NameOf(language)} sound");
    }

    public static IEnumerable<object[]> EveryLanguage => RealData.Languages.Select(l => new object[] { l });

    [Fact]
    public void Every_source_names_where_it_comes_from_and_its_license()
    {
        var sources = SourceCatalog.For(SourceCatalog.Languages);
        Assert.Equal(sources.Count, sources.Select(s => s.File).Distinct().Count());
        Assert.Equal(sources.Count, sources.Select(s => s.Url).Distinct().Count());
        foreach (var source in sources)
        {
            Assert.StartsWith("https://", source.Url);
            Assert.StartsWith("https://", source.Page);
            Assert.StartsWith("https://", source.LicenseUrl);
            Assert.NotEmpty(source.License);
            Assert.NotEmpty(source.ShortLicense);
            Assert.True(source.Size > 0, source.File);
        }
    }

    [Fact]
    public void All_seven_come_to_about_what_the_docs_say()
    {
        var gigabytes = SourceCatalog.For(SourceCatalog.Languages).Sum(s => s.Size) / 1e9;
        Assert.InRange(gigabytes, 8.5, 9.8);
    }

    [Fact]
    public void The_build_command_names_every_source_it_downloads()
    {
        foreach (var languages in new[] { new[] { "de" }, new[] { "it", "ru" }, SourceCatalog.Languages.ToArray() })
        {
            var arguments = string.Join(' ', SourceCatalog.BuildArguments(languages, "program", "out"));
            Assert.Contains($"--langs {string.Join(',', languages.OrderBy(l => Array.IndexOf(SourceCatalog.Languages.ToArray(), l)))}", arguments);
            foreach (var source in SourceCatalog.For(languages))
            {
                var folder = Path.GetDirectoryName(source.File)!.Replace('\\', '/');
                Assert.Contains(folder is "sources/wordlists" or "sources/lemmas" ? folder : source.File, arguments);
            }
        }
    }

    [Fact]
    public void German_gets_no_capitalization_check()
    {
        var arguments = SourceCatalog.BuildArguments(new[] { "de" }, "program", "out");
        Assert.Equal("en=sources/leipzig/eng_news_2023_1M.tar.gz", arguments[arguments.ToList().IndexOf("--capitalization") + 1]);
    }
}
