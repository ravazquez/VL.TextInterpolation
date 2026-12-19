namespace VL.TextInterpolation.Packs;

/// <summary>One file a build needs, as its publisher publishes it.</summary>
/// <param name="Title">Who and what it is; sources sharing a title share one row on the licenses page.</param>
/// <param name="Detail">Which of those it is, when several share the title (a language).</param>
/// <param name="Page">The page people read about it on.</param>
/// <param name="License">Its license, in full.</param>
/// <param name="ShortLicense">Its license in a word, for the status line.</param>
/// <param name="LicenseUrl">Where that license is.</param>
/// <param name="UsedFor">What the packs take from it.</param>
/// <param name="Url">Where the file is downloaded from.</param>
/// <param name="File">Where it goes, relative to the folder.</param>
/// <param name="Size">Its size when this list was written (2026-11-07), for estimates before a Check.</param>
internal sealed record Source(string Title, string? Detail, string Page, string License, string ShortLicense, string LicenseUrl, string UsedFor, string Url, string File, long Size)
{
    /// <summary>The source in a few words: its title, and which one it is.</summary>
    public string Name => Detail is null ? Title : $"{Title}, {Detail}";
}

/// <summary>
/// Every source a build reads, and which of them each language needs. The list every download and
/// build goes by; docs/DATA.md says why each is there. Nothing here is ours: each file comes
/// directly from its publisher.
/// </summary>
internal static class SourceCatalog
{
    private const string CcBySa = "https://creativecommons.org/licenses/by-sa/4.0/";
    private const string Raw = "https://raw.githubusercontent.com";

    private sealed record Language(string Code, string Name, string SoundFile, string SoundList, long SoundSize, long WiktionarySize, string? Corpus, long CorpusSize, long WordsSize, long LemmasSize);

    // Corpus: the Leipzig corpus, for a language that doesn't capitalize every noun.
    private static readonly Language[] All =
    {
        new("en", "English", "ipa-dict/en_US.txt", "en_US", 3_180_267, 3_082_476_978, "eng", 287_898_033, 622_749, 808_104),
        new("es", "Spanish", "ipa-dict/es_ES.txt", "es_ES", 16_310_951, 103_584_114, "spa", 292_700_730, 658_626, 11_141_155),
        new("de", "German", "ipa-dict/de.txt", "de", 30_726_400, 312_173_123, null, 0, 662_497, 9_181_798),
        new("fr", "French", "ipa-dict/fr_FR.txt", "fr_FR", 6_152_841, 736_596_796, "fra", 254_488_258, 653_452, 4_956_559),
        new("it", "Italian", "wikipron/ita_latn_broad.tsv", "ita_latn_broad", 2_618_651, 44_076_364, "ita", 258_944_390, 653_205, 7_917_510),
        new("ru", "Russian", "wikipron/rus_cyrl_narrow.tsv", "rus_cyrl_narrow", 21_077_222, 285_783_049, "rus", 229_182_330, 998_861, 21_902_408),
        new("pt", "Portuguese", "wikipron/por_latn_bz_broad.tsv", "por_latn_bz_broad", 5_619_586, 37_273_122, "por", 264_635_963, 652_361, 19_281_131),
    };

    /// <summary>The languages a build can make, by code.</summary>
    public static IReadOnlyList<string> Languages { get; } = All.Select(l => l.Code).ToArray();

    /// <summary>Whether a language can be built.</summary>
    public static bool Knows(string code) => All.Any(l => l.Code == code);

    /// <summary>A language's name, in English.</summary>
    public static string NameOf(string code) => All.First(l => l.Code == code).Name;

    /// <summary>
    /// Every file a build of these languages reads. English comes along whatever is chosen, except
    /// its pronunciations: the English edition decides every language's words, and meaning packs
    /// curate English too, for the translation points.
    /// </summary>
    public static IReadOnlyList<Source> For(IReadOnlyList<string> languages)
    {
        var chosen = All.Where(l => languages.Contains(l.Code)).ToArray();
        var curated = All.Where(l => l.Code == "en" || languages.Contains(l.Code)).ToArray();

        var sources = new List<Source>
        {
            new("ConceptNet Numberbatch 19.08", null, "https://github.com/commonsense/conceptnet-numberbatch",
                "CC BY-SA 4.0", "CC BY-SA", CcBySa, "meaning",
                "https://conceptnet.s3.amazonaws.com/downloads/2019/numberbatch/numberbatch-19.08.txt.gz",
                "sources/numberbatch/numberbatch-19.08.txt.gz", 3_191_580_656),
        };
        foreach (var language in curated)
        {
            var site = language.Code == "en" ? "dictionary" : $"{language.Code}wiktionary";
            sources.Add(new($"Wiktionary, {language.Name} edition (kaikki.org)", null, $"https://kaikki.org/{site}/rawdata.html",
                "CC BY-SA 4.0", "CC BY-SA", CcBySa, language.Code == "en" ? "every pack" : $"every {language.Name} pack",
                $"https://kaikki.org/{site}/raw-wiktextract-data.jsonl.gz",
                $"sources/wiktionary/{language.Code}/raw-wiktextract-data.jsonl.gz", language.WiktionarySize));
        }
        foreach (var language in curated)
            sources.Add(new("FrequencyWords", language.Code, "https://github.com/hermitdave/FrequencyWords",
                "CC BY-SA 4.0", "CC BY-SA", CcBySa, "every pack",
                $"{Raw}/hermitdave/FrequencyWords/master/content/2018/{language.Code}/{language.Code}_50k.txt",
                $"sources/wordlists/{language.Code}_50k.txt", language.WordsSize));
        foreach (var language in curated)
            sources.Add(new("Lemmatization Lists", language.Code, "https://github.com/michmech/lemmatization-lists",
                "ODbL 1.0", "ODbL", "https://opendatacommons.org/licenses/odbl/1-0/", "meaning, sound, profanity",
                $"{Raw}/michmech/lemmatization-lists/master/lemmatization-{language.Code}.txt",
                $"sources/lemmas/lemmatization-{language.Code}.txt", language.LemmasSize));
        foreach (var language in chosen)
            sources.Add(Sound(language));
        foreach (var language in curated.Where(l => l.Corpus is not null))
            sources.Add(new("Leipzig Corpora Collection, news 2023", language.Code, "https://wortschatz.uni-leipzig.de/en/download",
                "CC BY", "CC BY", "https://wortschatz.uni-leipzig.de/en/usage", "telling names from words; no text is kept",
                $"https://downloads.wortschatz-leipzig.de/corpora/{language.Corpus}_news_2023_1M.tar.gz",
                $"sources/leipzig/{language.Corpus}_news_2023_1M.tar.gz", language.CorpusSize));
        return sources;
    }

    private static Source Sound(Language language)
    {
        var usedFor = $"{language.Name} sound";
        if (language.SoundFile.StartsWith("wikipron/", StringComparison.Ordinal))
            return new("WikiPron", language.Code, "https://github.com/CUNY-CL/wikipron",
                "CC BY-SA 4.0 (Wiktionary's)", "CC BY-SA", CcBySa, usedFor,
                $"{Raw}/CUNY-CL/wikipron/master/data/scrape/tsv/{language.SoundList}.tsv",
                $"sources/{language.SoundFile}", language.SoundSize);
        const string page = "https://github.com/open-dict-data/ipa-dict";
        const string mit = "https://github.com/open-dict-data/ipa-dict/blob/master/LICENSE";
        var url = $"{Raw}/open-dict-data/ipa-dict/master/data/{language.SoundList}.txt";
        var file = $"sources/{language.SoundFile}";
        return language.Code switch
        {
            "en" => new("ipa-dict, en_US (from the CMU Pronouncing Dictionary)", null, page, "MIT and CMU's BSD-style license", "MIT", "https://github.com/cmusphinx/cmudict/blob/master/LICENSE", usedFor, url, file, language.SoundSize),
            "de" => new("ipa-dict, de (german-ipa-dict, from Wiktionary)", null, page, "CC BY-SA", "CC BY-SA", CcBySa, usedFor, url, file, language.SoundSize),
            "es" => new("ipa-dict, es_ES (generated by spanish-pronunciation-rules-php)", null, page, "MIT; its word list's source is not stated", "MIT", mit, usedFor, url, file, language.SoundSize),
            _ => new($"ipa-dict, {language.SoundList}", null, page, "MIT", "MIT", mit, usedFor, url, file, language.SoundSize),
        };
    }

    /// <summary>
    /// The command line that builds these languages' packs of every kind from the sources in the
    /// folder (the program runs there, so the folder's own path never needs quoting or splitting).
    /// </summary>
    /// <param name="languages">The languages to build.</param>
    /// <param name="program">The folder holding the build program and its blocklists and allowlists.</param>
    /// <param name="output">Where the packs go, relative to the folder.</param>
    public static IReadOnlyList<string> BuildArguments(IReadOnlyList<string> languages, string program, string output)
    {
        var chosen = All.Where(l => languages.Contains(l.Code)).ToArray();
        var curated = All.Where(l => l.Code == "en" || languages.Contains(l.Code)).ToArray();
        var arguments = new List<string>
        {
            "--langs", string.Join(",", chosen.Select(l => l.Code)),
            "--wordlists", "sources/wordlists",
            "--lemmas", "sources/lemmas",
            "--blocklists", Path.Combine(program, "blocklists"),
            "--allowlists", Path.Combine(program, "allowlists"),
            "--profanitylists", Path.Combine(program, "profanitylists"),
            "--top", "50000",
            "--numberbatch", "sources/numberbatch/numberbatch-19.08.txt.gz",
            "--semantic-out", $"{output}/semantic/{{lang}}.sempack",
            "--phonetic-out", $"{output}/phonetic/{{lang}}.txt",
            "--rarity-out", $"{output}/rarity/{{lang}}.txt",
            "--profanity-out", $"{output}/profanity/{{lang}}.txt",
            "--wiktionary", string.Join(",", curated.Select(l => $"{l.Code}=sources/wiktionary/{l.Code}/raw-wiktextract-data.jsonl.gz")),
            "--capitalization", string.Join(",", curated.Where(l => l.Corpus is not null).Select(l => $"{l.Code}=sources/leipzig/{l.Corpus}_news_2023_1M.tar.gz")),
        };
        foreach (var (flag, folder) in new[] { ("--ipa-dict", "ipa-dict/"), ("--wikipron", "wikipron/") })
        {
            var files = chosen.Where(l => l.SoundFile.StartsWith(folder, StringComparison.Ordinal)).Select(l => $"{l.Code}=sources/{l.SoundFile}").ToArray();
            if (files.Length > 0)
                arguments.AddRange(new[] { flag, string.Join(",", files) });
        }
        return arguments;
    }

    /// <summary>The kinds of pack a build makes, each in its own folder under packs, and each pack's file name.</summary>
    public static IEnumerable<(string Kind, string Extension)> Kinds { get; } = new[]
    {
        ("semantic", ".sempack"), ("phonetic", ".txt"), ("rarity", ".txt"), ("profanity", ".txt"),
    };
}
