using System.Diagnostics;
using VL.TextInterpolation.Semantic;

// PackBuilder — the semantic preprocessing pipeline (docs/DESIGN.md §11, §13; docs/DATA.md).
// Builds ONE PACK PER LANGUAGE in a single pass over the Numberbatch source (plain or the
// published .gz): curates each language's vocabulary (frequency cut + lemma filter + that
// language's blocklist — word quality is a DATA decision), keeps every (spelling, language)
// reading, builds each pack's nearest-neighbour index, and saves {lang}.sempack. Languages are
// an unordered selection: nothing about one language depends on another or on the order given.
//
// Usage:
//   dotnet run --project tools/PackBuilder -c Release -- \
//     --source src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
//     --langs en,es,de,fr,it,ru,pt \
//     --wordlists src/Data/sources/wordlists \
//     --lemmas src/Data/sources/lemmas \
//     --blocklists tools/PackBuilder/blocklists \
//     --top 50000 \
//     --out src/Data/processed/numberbatch/{lang}.sempack
//
// Per-language curation files (each optional; a missing one is reported):
//   wordlists/<lang>_50k.txt         frequency-ranked "word count" lines (hermitdave/FrequencyWords)
//   lemmas/lemmatization-<lang>.txt  "lemma<TAB>form" lines (michmech/lemmatization-lists)
//   blocklists/<lang>.txt            one vetoed word per line, # comments (ours, committed)

string[] knownFlags = { "source", "langs", "out", "wordlists", "lemmas", "blocklists", "top" };

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return args.Length == 0 ? 1 : 0;
}

Dictionary<string, string> args_;
string source, output;
string[] langs;
string? wordlistDir, lemmaDir, blocklistDir;
int top;
try
{
    args_ = ParseArgs(args);
    source = Require("source");
    langs = Require("langs").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    output = Require("out");
    wordlistDir = Get("wordlists");
    lemmaDir = Get("lemmas");
    blocklistDir = Get("blocklists");
    top = Get("top") is { } t
        ? int.TryParse(t, out var parsed) && parsed > 0
            ? parsed
            : throw new ArgumentException($"--top must be a positive integer, got '{t}'")
        : 50_000;

    if (!File.Exists(source))
        throw new ArgumentException($"--source file not found: {source}");
    if (langs.Length == 0)
        throw new ArgumentException("--langs must name at least one language (e.g. --langs en,es)");
    if (langs.Length > 1 && !output.Contains("{lang}"))
        throw new ArgumentException("--out must contain {lang} when building several languages — one pack per language (e.g. .../{lang}.sempack)");
    if (wordlistDir is not null && !Directory.Exists(wordlistDir))
        throw new ArgumentException($"--wordlists directory not found: {wordlistDir}");
    if (lemmaDir is not null && !Directory.Exists(lemmaDir))
        throw new ArgumentException($"--lemmas directory not found: {lemmaDir}");
    if (blocklistDir is not null && !Directory.Exists(blocklistDir))
        throw new ArgumentException($"--blocklists directory not found: {blocklistDir}");
}
catch (ArgumentException e)
{
    Console.Error.WriteLine($"error: {e.Message}");
    Console.Error.WriteLine();
    PrintUsage();
    return 1;
}

var sw = Stopwatch.StartNew();

// 1. Per-language curation: allowlist (top-N frequent minus inflected forms) and blocklist.
Dictionary<string, ISet<string>>? allowlists = wordlistDir is null ? null : new(StringComparer.OrdinalIgnoreCase);
var blocklists = new Dictionary<string, ISet<string>>(StringComparer.OrdinalIgnoreCase);
foreach (var lang in langs)
{
    if (allowlists is not null)
    {
        var freqFile = Path.Combine(wordlistDir!, $"{lang}_50k.txt");
        if (!File.Exists(freqFile))
        {
            Console.WriteLine($"  [{lang}] no wordlist at {freqFile} — keeping ALL {lang} words");
        }
        else
        {
            var allow = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in File.ReadLines(freqFile))
            {
                if (allow.Count >= top) break;
                var word = line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } p ? p[0] : "";
                if (word.Length > 1 && word.All(char.IsLetter)) allow.Add(word);
            }
            int beforeLemma = allow.Count;
            if (beforeLemma < top)
                Console.WriteLine($"  [{lang}] note: wordlist yields only {beforeLemma:N0} usable words — below --top {top:N0}; a longer frequency list would widen the vocabulary");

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

    // Blocklist: vetoes apply to THIS language only (vetoing English "sotto" keeps Italian "sotto").
    if (blocklistDir is not null)
    {
        var blockFile = Path.Combine(blocklistDir, $"{lang}.txt");
        if (File.Exists(blockFile))
        {
            var vetoed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in File.ReadLines(blockFile))
            {
                var word = line.Trim();
                if (word.Length > 0 && !word.StartsWith('#')) vetoed.Add(word);
            }
            blocklists[lang] = vetoed;
            Console.WriteLine($"  [{lang}] blocklist: {vetoed.Count:N0} words vetoed");
        }
        else
        {
            Console.WriteLine($"  [{lang}] no blocklist at {blockFile}");
        }
    }
}

// 2. One pass over the source: every requested language's readings, each kept as a
//    (spelling, language) pair — nothing resolves across languages.
Console.WriteLine($"loading vectors from {source} ...");
var vectors = NumberbatchLoader.Load(source, langs, wordsByLanguage: allowlists, excludeByLanguage: blocklists);

var perLanguage = langs.ToDictionary(l => l, _ => new WordVectors(), StringComparer.OrdinalIgnoreCase);
for (int row = 0; row < vectors.Count; row++)
    if (perLanguage.TryGetValue(vectors.LanguageAt(row), out var store))
        store.Add(vectors.WordAt(row), vectors.LanguageAt(row), vectors.RawVector(row));
Console.WriteLine($"  {vectors.Count:N0} readings in {sw.Elapsed.TotalSeconds:F0}s " +
    $"({string.Join(", ", langs.Select(l => $"{l}:{perLanguage[l].Count:N0}"))})");

// 3. Fail loudly instead of writing a useless pack: every requested language must have data.
var empty = langs.Where(l => perLanguage[l].Count == 0).ToArray();
if (empty.Length > 0)
{
    Console.Error.WriteLine($"error: no vectors found for [{string.Join(", ", empty)}] in {source} — wrong source file, " +
        "or a language Numberbatch does not cover. No packs were written.");
    return 1;
}

// 4. One pack per language: its own index, saved as {lang}.sempack.
foreach (var lang in langs)
{
    sw.Restart();
    var store = perLanguage[lang];
    var path = output.Replace("{lang}", lang);
    SemanticPack.Save(path, store, new IvfIndex(store));
    Console.WriteLine($"  [{lang}] saved {path} ({new FileInfo(path).Length / (1024.0 * 1024.0):F0} MB, {store.Count:N0} words) in {sw.Elapsed.TotalSeconds:F1}s");
}
return 0;

Dictionary<string, string> ParseArgs(string[] raw)
{
    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (int i = 0; i < raw.Length; i++)
    {
        if (!raw[i].StartsWith("--"))
            throw new ArgumentException($"unexpected argument '{raw[i]}' (flags are --name value)");
        var name = raw[i][2..];
        if (!knownFlags.Contains(name, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"unknown flag --{name}");
        if (i + 1 >= raw.Length || raw[i + 1].StartsWith("--"))
            throw new ArgumentException($"flag --{name} is missing its value");
        map[name] = raw[++i];
    }
    return map;
}

string Require(string key) => Get(key) ?? throw new ArgumentException($"missing required argument --{key}");
string? Get(string key) => args_.TryGetValue(key, out var v) ? v : null;

static void PrintUsage()
{
    Console.WriteLine("""
        PackBuilder — build one .sempack per language from ConceptNet Numberbatch (docs/DATA.md).

        Usage:
          dotnet run --project tools/PackBuilder -c Release -- \
            --source src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
            --langs en,es,de,fr,it,ru,pt \
            --wordlists src/Data/sources/wordlists \
            --lemmas src/Data/sources/lemmas \
            --blocklists tools/PackBuilder/blocklists \
            --top 50000 \
            --out src/Data/processed/numberbatch/{lang}.sempack

        Required:
          --source <file>       Numberbatch text file, plain or .gz as published
          --langs <l1,l2,..>    languages to build (an unordered selection)
          --out <path>          pack path; must contain {lang} when building several languages

        Optional (per-language files; a missing one is reported):
          --wordlists <dir>     <lang>_50k.txt frequency lists (hermitdave/FrequencyWords);
                                missing = keep ALL of that language's words
          --lemmas <dir>        lemmatization-<lang>.txt (michmech/lemmatization-lists);
                                missing = inflected forms stay
          --blocklists <dir>    <lang>.txt, one vetoed word per line (# comments) — vetoes
                                apply to that language only
          --top <n>             frequency cut per language (default 50000). NOTE: capped by the
                                wordlist file's own length — a _50k list caps the cut at ~50k.
        """);
}
