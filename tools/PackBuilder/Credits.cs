using System.Text;

// The credits beside every pack ({lang}.credits.txt next to {lang}.sempack or {lang}.txt): which
// datasets it was built from, their licenses and the notices they ask for, and which files this
// build read (name, size, date) — for whoever built it, and for crediting a work made with it.
// The licenses as each source stated them on 2026-11-02 (docs/DATA.md, Licenses).
static class Credits
{
    public enum Dataset { Numberbatch, Wiktionary, FrequencyWords, LemmaLists, Leipzig, IpaDict, WikiPron, OurLists }

    // One dataset a pack was built from, and the files of it this build read.
    public sealed record Source(Dataset Dataset, IReadOnlyList<string> Files);

    public static void Write(string packPath, string kind, string language, IReadOnlyList<Source> sources)
    {
        var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(packPath))!, $"{Path.GetFileNameWithoutExtension(packPath)}.credits.txt");
        bool lemmas = sources.Any(s => s.Dataset == Dataset.LemmaLists);
        var text = new StringBuilder();
        text.AppendLine($"{Path.GetFileName(packPath)} — the {kind} pack for {language}, built {DateTime.Now:yyyy-MM-dd} by PackBuilder (VL.TextInterpolation),");
        text.AppendLine("from the files below, downloaded by whoever built it.");
        text.AppendLine();
        text.AppendLine("License: CC BY-SA 4.0 (https://creativecommons.org/licenses/by-sa/4.0/). It is adapted from the datasets");
        text.Append("below: words selected, checked against Wiktionary, filtered, lowercased and reformatted");
        text.AppendLine(kind == "semantic" ? "; words and their" : ".");
        if (kind == "semantic") text.AppendLine("translations share points, and a nearest-neighbor index is added.");
        if (lemmas)
        {
            text.AppendLine("It also contains information from Lemmatization Lists, under the ODbL 1.0, a share-alike license not");
            text.AppendLine("known to be compatible with CC BY-SA 4.0: keep this pack to yourself (docs/DATA.md, Licenses).");
        }
        text.AppendLine();
        text.AppendLine("Showing a work made with it in public: credit the datasets below.");
        if (lemmas) text.AppendLine("The Lemmatization Lists' license requires its notice there.");
        text.AppendLine((lemmas ? "The others" : "They") + " ask for credit when their data itself is shared, which showing a few words is not;");
        text.AppendLine("credit them anyway.");
        text.AppendLine();
        text.AppendLine("Datasets");
        foreach (var source in sources)
        {
            text.AppendLine();
            foreach (var line in Describe(source))
                text.AppendLine("  " + line);
            foreach (var file in source.Files)
                text.AppendLine("    file: " + Describe(file));
        }
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
    }

    private static IEnumerable<string> Describe(Source source)
    {
        switch (source.Dataset)
        {
            case Dataset.Numberbatch:
                yield return "ConceptNet Numberbatch 19.08, by Luminoso Technologies, Inc. — CC BY-SA 4.0 — https://github.com/commonsense/conceptnet-numberbatch";
                yield return "\"This data contains semantic vectors from ConceptNet Numberbatch, by Luminoso Technologies, Inc. You may";
                yield return "redistribute or modify the data under the terms of the CC-By-SA 4.0 license.\" Numberbatch is built on";
                yield return "ConceptNet 5.7 (data from Wiktionary, WordNet and Open Mind Common Sense contributors), GloVe, word2vec";
                yield return "and parallel text from OpenSubtitles 2016. WordNet 3.0 Copyright 2006 by Princeton University.";
                break;
            case Dataset.Wiktionary:
                yield return "Wiktionary, by its contributors, extracted by kaikki.org (wiktextract) — CC BY-SA 4.0 (and GFDL) —";
                yield return "https://kaikki.org, https://www.wiktionary.org";
                break;
            case Dataset.FrequencyWords:
                yield return "FrequencyWords by Hermit Dave, from OpenSubtitles 2018 (http://www.opensubtitles.org/) — CC BY-SA 4.0 —";
                yield return "https://github.com/hermitdave/FrequencyWords";
                break;
            case Dataset.LemmaLists:
                yield return "Lemmatization Lists by Michal Měchura — ODbL 1.0 — https://github.com/michmech/lemmatization-lists";
                yield return "\"Contains information from Lemmatization Lists, which is made available here under the Open Database";
                yield return "License (ODbL)\": https://opendatacommons.org/licenses/odbl/1-0/";
                break;
            case Dataset.Leipzig:
                yield return "Leipzig Corpora Collection, Wortschatz, Leipzig University — CC BY — https://wortschatz.uni-leipzig.de/en/download";
                yield return "(read to tell names from words: no text is kept)";
                break;
            case Dataset.IpaDict:
                yield return "ipa-dict (open-dict-data) — MIT, © 2016 dohliam — https://github.com/open-dict-data/ipa-dict";
                foreach (var file in source.Files)
                    foreach (var line in IpaDictList(Path.GetFileNameWithoutExtension(file)))
                        yield return line;
                break;
            case Dataset.WikiPron:
                yield return "WikiPron (CUNY-CL), scraped from Wiktionary — Wiktionary's CC BY-SA — https://github.com/CUNY-CL/wikipron";
                yield return "(WikiPron asks to be cited: Lee et al., Massively multilingual pronunciation mining with WikiPron, LREC 2020)";
                break;
            case Dataset.OurLists:
                yield return "VL.TextInterpolation's blocklists, allowlists and profanity lists — MIT";
                break;
        }
    }

    // ipa-dict's lists keep their own sources' licenses (its README's credits).
    private static IEnumerable<string> IpaDictList(string list) => list switch
    {
        "en_US" => new[]
        {
            "en_US: from cmudict-ipa (MIT, © 2016 Lingliang Zhang) and the CMU Pronouncing Dictionary",
            "(© 1993-2015 Carnegie Mellon University, BSD-style license: https://github.com/cmusphinx/cmudict/blob/master/LICENSE)",
        },
        "de" => new[] { "de: from german-ipa-dict by devio-at, from Wiktionary — CC BY-SA" },
        "es_ES" => new[] { "es_ES: generated with spanish-pronunciation-rules-php; the word list's source is not stated" },
        "fr_FR" => new[] { "fr_FR: the ipa-dict project's own — MIT" },
        _ => new[] { $"{list}: see https://github.com/open-dict-data/ipa-dict#credits for its source and license" },
    };

    private static string Describe(string file)
    {
        var info = new FileInfo(file);
        var name = $"{info.Directory?.Name}/{info.Name}"; // en/raw-wiktextract-data.jsonl.gz, blocklists/de.txt
        return info.Exists ? $"{name} ({info.Length:N0} bytes, {info.LastWriteTime:yyyy-MM-dd})" : name;
    }
}
