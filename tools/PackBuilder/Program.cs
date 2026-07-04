using System.Diagnostics;
using VL.TextInterpolation.Semantic;

// PackBuilder — the semantic preprocessing pipeline (docs/DESIGN.md §11, §13).
// Curates a vocabulary per language (frequency cut + lemma filtering — word quality is a DATA
// decision), loads the matching Numberbatch vectors with language priority, builds the
// nearest-neighbour index, and saves everything as one .sempack for fast loading.
//
// Usage:
//   dotnet run --project tools/PackBuilder -c Release -- \
//     --source src/Data/numberbatch/numberbatch-5lang.txt \
//     --langs en,es,de,it,fr \
//     --wordlists src/Data/wordlists \
//     --lemmas src/Data/lemmas \
//     --top 50000 \
//     --out src/Data/numberbatch/5lang-common.sempack
//
// Expected data files (all optional except --source/--langs/--out):
//   wordlists/<lang>_50k.txt        frequency-ranked "word count" lines (hermitdave/FrequencyWords)
//   lemmas/lemmatization-<lang>.txt "lemma<TAB>form" lines (michmech/lemmatization-lists)

var args_ = ParseArgs(args);
string source = Require("source");
string[] langs = Require("langs").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
string output = Require("out");
string? wordlistDir = Get("wordlists");
string? lemmaDir = Get("lemmas");
int top = Get("top") is { } t ? int.Parse(t) : 50_000;

var sw = Stopwatch.StartNew();

// 1. Per-language allowlists: top-N frequent words, minus inflected forms of other words.
Dictionary<string, ISet<string>>? allowlists = null;
if (wordlistDir is not null)
{
    allowlists = new(StringComparer.OrdinalIgnoreCase);
    foreach (var lang in langs)
    {
        var freqFile = Path.Combine(wordlistDir, $"{lang}_50k.txt");
        if (!File.Exists(freqFile))
        {
            Console.WriteLine($"  [{lang}] no wordlist at {freqFile} — keeping ALL {lang} words");
            continue;
        }

        var allow = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(freqFile))
        {
            if (allow.Count >= top) break;
            var word = line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } p ? p[0] : "";
            if (word.Length > 1 && word.All(char.IsLetter)) allow.Add(word);
        }
        int beforeLemma = allow.Count;

        // Lemma filter: drop words that are inflected forms of ANOTHER word (kittens, yelled,
        // colours...; irregulars like mice/went too). A word that is ALSO a lemma in its own
        // right stays — e.g. German "Feuer" (noun) is a form of "feuern" (verb) but must survive.
        var lemmaFile = lemmaDir is not null ? Path.Combine(lemmaDir, $"lemmatization-{lang}.txt") : null;
        if (lemmaFile is not null && File.Exists(lemmaFile))
        {
            var lemmas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var forms = new List<(string Lemma, string Form)>();
            foreach (var line in File.ReadLines(lemmaFile))
            {
                var parts = line.Split('\t', StringSplitOptions.TrimEntries);
                if (parts.Length != 2) continue;
                string lemma = parts[0].Trim('﻿'); // some lists start with a BOM
                lemmas.Add(lemma);
                forms.Add((lemma, parts[1]));
            }
            foreach (var (lemma, form) in forms)
                if (!form.Equals(lemma, StringComparison.OrdinalIgnoreCase) && !lemmas.Contains(form))
                    allow.Remove(form);
        }
        else
        {
            Console.WriteLine($"  [{lang}] no lemma list — inflected forms stay in the vocabulary");
        }

        allowlists[lang] = allow;
        Console.WriteLine($"  [{lang}] allowlist: {allow.Count:N0} words (top {top:N0} frequent, {beforeLemma - allow.Count:N0} inflected forms removed)");
    }
}

// 2. Load the matching vectors (language priority = the order given in --langs).
Console.WriteLine($"loading vectors from {source} ...");
var vectors = NumberbatchLoader.Load(source, langs, wordsByLanguage: allowlists);
Console.WriteLine($"  {vectors.Count:N0} vectors in {sw.Elapsed.TotalSeconds:F0}s " +
    $"({string.Join(", ", langs.Select(l => $"{l}:{CountLang(vectors, l):N0}"))})");

// 3. Build the index and save the pack.
sw.Restart();
var index = new IvfIndex(vectors);
Console.WriteLine($"built index in {sw.Elapsed.TotalSeconds:F1}s");

sw.Restart();
SemanticPack.Save(output, vectors, index);
Console.WriteLine($"saved {output} ({new FileInfo(output).Length / (1024.0 * 1024.0):F0} MB) in {sw.Elapsed.TotalSeconds:F1}s");
return 0;

static int CountLang(WordVectors v, string lang)
{
    int n = 0;
    for (int i = 0; i < v.Count; i++)
        if (v.LanguageOf(v.Words[i]).Equals(lang, StringComparison.OrdinalIgnoreCase)) n++;
    return n;
}

Dictionary<string, string> ParseArgs(string[] raw)
{
    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (int i = 0; i < raw.Length - 1; i++)
        if (raw[i].StartsWith("--")) map[raw[i][2..]] = raw[++i];
    return map;
}

string Require(string key) => Get(key) ?? throw new ArgumentException($"missing required argument --{key}");
string? Get(string key) => args_.TryGetValue(key, out var v) ? v : null;
