using System.Diagnostics;
using VL.TextInterpolation.Semantic;

// PackBuilder — the semantic preprocessing pipeline (docs/DESIGN.md §11, §13).
// Curates a vocabulary per language (frequency cut + lemma filtering — word quality is a DATA
// decision), loads the matching Numberbatch vectors with language priority, builds the
// nearest-neighbour index, and saves everything as one .sempack for fast loading.
//
// Usage:
//   dotnet run --project tools/PackBuilder -c Release -- \
//     --source src/Data/processed/numberbatch/numberbatch-6lang.txt \
//     --langs en,es,de,it,fr \
//     --wordlists src/Data/sources/wordlists \
//     --lemmas src/Data/sources/lemmas \
//     --top 50000 \
//     --out src/Data/processed/numberbatch/6lang-common.sempack
//
// Expected data files (all optional except --source/--langs/--out):
//   wordlists/<lang>_50k.txt        frequency-ranked "word count" lines (hermitdave/FrequencyWords)
//   lemmas/lemmatization-<lang>.txt "lemma<TAB>form" lines (michmech/lemmatization-lists)

string[] knownFlags = { "source", "langs", "out", "wordlists", "lemmas", "top", "center", "exclude" };

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return args.Length == 0 ? 1 : 0;
}

Dictionary<string, string> args_;
string source, output;
string[] langs;
string? wordlistDir, lemmaDir, excludeFile;
int top, center;
try
{
    args_ = ParseArgs(args);
    source = Require("source");
    langs = Require("langs").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    output = Require("out");
    wordlistDir = Get("wordlists");
    lemmaDir = Get("lemmas");
    excludeFile = Get("exclude");
    top = Get("top") is { } t
        ? int.TryParse(t, out var parsed) && parsed > 0
            ? parsed
            : throw new ArgumentException($"--top must be a positive integer, got '{t}'")
        : 50_000;
    center = Get("center") is { } c
        ? int.TryParse(c, out var comps) && comps >= 0
            ? comps
            : throw new ArgumentException($"--center must be a non-negative integer, got '{c}'")
        : 0;

    if (!File.Exists(source))
        throw new ArgumentException($"--source file not found: {source}");
    if (langs.Length == 0)
        throw new ArgumentException("--langs must name at least one language (e.g. --langs en,es)");
    if (wordlistDir is not null && !Directory.Exists(wordlistDir))
        throw new ArgumentException($"--wordlists directory not found: {wordlistDir}");
    if (lemmaDir is not null && !Directory.Exists(lemmaDir))
        throw new ArgumentException($"--lemmas directory not found: {lemmaDir}");
    if (excludeFile is not null && !File.Exists(excludeFile))
        throw new ArgumentException($"--exclude file not found: {excludeFile}");
}
catch (ArgumentException e)
{
    Console.Error.WriteLine($"error: {e.Message}");
    Console.Error.WriteLine();
    PrintUsage();
    return 1;
}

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

// 2. The blocklist: words vetoed outright, any language (junk tokens, slurs).
IReadOnlySet<string>? exclude = null;
if (excludeFile is not null)
{
    var vetoed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var line in File.ReadLines(excludeFile))
    {
        var word = line.Trim();
        if (word.Length > 0 && !word.StartsWith('#')) vetoed.Add(word);
    }
    exclude = vetoed;
    Console.WriteLine($"  blocklist: {vetoed.Count:N0} words vetoed ({excludeFile})");
}

// 3. Load the matching vectors (language priority = the order given in --langs).
Console.WriteLine($"loading vectors from {source} ...");
var vectors = NumberbatchLoader.Load(source, langs, wordsByLanguage: allowlists, exclude: exclude);
Console.WriteLine($"  {vectors.Count:N0} vectors in {sw.Elapsed.TotalSeconds:F0}s " +
    $"({string.Join(", ", langs.Select(l => $"{l}:{CountLang(vectors, l):N0}"))})");

// 4. Optional post-processing: mean-center + remove top principal components
//    (all-but-the-top, Mu & Viswanath 2018) — sharpens neighbours and gradient midpoints.
if (center > 0)
{
    sw.Restart();
    EmbeddingPostProcess.AllButTheTop(vectors, center);
    Console.WriteLine($"centered (removed top {center} components) in {sw.Elapsed.TotalSeconds:F1}s");
}

// 5. Build the index and save the pack.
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
        if (v.LanguagesOf(v.Words[i]).Contains(lang, StringComparer.OrdinalIgnoreCase)) n++;
    return n;
}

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
        PackBuilder — preprocess ConceptNet Numberbatch vectors into a .sempack (docs/DATA.md).

        Usage:
          dotnet run --project tools/PackBuilder -c Release -- \
            --source src/Data/processed/numberbatch/numberbatch-6lang.txt \
            --langs en,es,de,it,fr \
            --wordlists src/Data/sources/wordlists \
            --lemmas src/Data/sources/lemmas \
            --top 50000 \
            --out src/Data/processed/numberbatch/6lang-common.sempack

        Required:
          --source <file>     Numberbatch text file (raw or pre-filtered)
          --langs <l1,l2,..>  languages to keep; order = priority for same-spelling collisions
          --out <file>        .sempack to write

        Optional:
          --wordlists <dir>   per-language frequency lists <lang>_50k.txt (hermitdave/FrequencyWords);
                              missing list = keep ALL of that language's words
          --lemmas <dir>      per-language lemmatization-<lang>.txt (michmech/lemmatization-lists);
                              missing list = inflected forms stay
          --top <n>           frequency cut per language (default 50000). NOTE: capped by the
                              wordlist file's own length — a _50k list caps the cut at ~50k.
          --center <n>        remove the common mean + top n principal components before
                              indexing (all-but-the-top; try 3 for 300-dim vectors; default 0 = off)
          --exclude <file>    blocklist: one word per line (# comments), vetoed in every
                              language — junk tokens, slurs; see tools/PackBuilder/blocklist.txt
        """);
}
