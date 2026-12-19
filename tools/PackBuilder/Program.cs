using System.Diagnostics;
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;

// PackBuilder — the preprocessing pipeline (docs/DESIGN.md §11, §13; docs/DATA.md), which the
// PackBuilder node runs from the package's packbuilder folder, and which can also be run by hand.
// Builds, per language, the data the runtime loads — with ONE curation shared by every space (the
// dictionary and capitalization checks, frequency cut, lemma filter, that language's blocklist
// and allowlist — word quality is a DATA decision):
//   • semantic: one pass over the Numberbatch source (plain or the published .gz), every
//     (spelling, language) reading kept, each pack's nearest-neighbor index → {lang}.sempack
//   • phonetic: each language's pronunciation source (ipa-dict or WikiPron), cleaned the same
//     way for every language, one reading per word → {lang}.txt (word<TAB>/ipa/<TAB>lang)
//   • rarity: each language's whole frequency list as a ranking for the Rarity affinity, most
//     common first (checked, cleaned and blocklisted like every word, but not cut or
//     lemma-filtered) → {lang}.txt
//     (word<TAB>lang)
//   • profanity: the vocabulary's vulgar words and slurs, from the English Wiktionary edition's
//     tags, and the words of that language's profanity list, for a navigator to avoid → {lang}.txt
//     (word<TAB>lang)
// Languages are an unordered selection, and a language's packs are the same whichever languages
// are built with it: its own Wiktionary edition is checked against the English edition alone, and
// meaning packs always curate English too, for the translation points. Every pack gets a credits
// file beside it ({lang}.credits.txt): the datasets it was built from and their licenses. Nothing is written unless every requested output has data for every language.
//
// Usage:
//   dotnet run --project tools/PackBuilder -c Release -- \
//     --langs en,es,de,fr,it,ru,pt \
//     --wordlists src/Data/sources/wordlists \
//     --lemmas src/Data/sources/lemmas \
//     --blocklists tools/PackBuilder/blocklists \
//     --allowlists tools/PackBuilder/allowlists \
//     --profanitylists tools/PackBuilder/profanitylists \
//     --top 50000 \
//     --numberbatch src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
//     --semantic-out src/Data/processed/semantic/{lang}.sempack \
//     --ipa-dict en=src/Data/sources/ipa-dict/en_US.txt,de=src/Data/sources/ipa-dict/de.txt,es=src/Data/sources/ipa-dict/es_ES.txt,fr=src/Data/sources/ipa-dict/fr_FR.txt \
//     --wikipron it=src/Data/sources/wikipron/ita_latn_broad.tsv,ru=src/Data/sources/wikipron/rus_cyrl_narrow.tsv,pt=src/Data/sources/wikipron/por_latn_bz_broad.tsv \
//     --phonetic-out src/Data/processed/phonetic/{lang}.txt \
//     --rarity-out src/Data/processed/rarity/{lang}.txt \
//     --profanity-out src/Data/processed/profanity/{lang}.txt \
//     --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=…,de=…,fr=…,it=…,ru=…,pt=… \
//     --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=…,fr=…,it=…,ru=…,pt=…
// (docs/DATA.md gives every path in full.)
//
// The dictionary check (optional for semantic, phonetic and rarity packs, needed for profanity
// packs): --wiktionary <edition>=<file>,..., e.g.
//   --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,de=src/Data/sources/wiktionary/de/raw-wiktextract-data.jsonl.gz,...
// keeps a word in a language only if the English edition or the language's own edition lists it
// there as a real word or one of its inflected forms (not only a name, a letter or a misspelling;
// for English words, not only a nonstandard or dialect spelling) — for every pack. With it, the capitalization check: --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,...
// takes a word running text almost always writes capitalized for a name (john, mike), unless
// its capitalized spelling is a word in its own right (Christmas, English, August).
//
// Per-language curation files (each optional; a missing one is reported):
//   wordlists/<lang>_50k.txt         frequency-ranked "word count" lines (hermitdave/FrequencyWords)
//   lemmas/lemmatization-<lang>.txt  "lemma<TAB>form" lines (michmech/lemmatization-lists)
//   blocklists/<lang>.txt            one vetoed word per line, # comments (ours, committed)
//   allowlists/<lang>.txt            one word per line kept whatever the checks say and never profane, # comments (ours, committed)
//   profanitylists/<lang>.txt        one profane word per line that the tags miss, # comments (ours, committed)

string[] knownFlags = { "langs", "wordlists", "lemmas", "blocklists", "allowlists", "profanitylists", "top", "numberbatch", "semantic-out", "ipa-dict", "wikipron", "phonetic-out", "rarity-out", "profanity-out", "wiktionary", "capitalization" };

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return args.Length == 0 ? 1 : 0;
}

Dictionary<string, string> args_;
string? numberbatch, semanticOut, phoneticOut, rarityOut, profanityOut;
string[] langs;
string[] curated; // the languages curated: those built, and English when meaning packs are built
string? wordlistDir, lemmaDir, blocklistDir, allowlistDir, profanityListDir;
var wiktionaryEditions = new List<(string Edition, string Path)>();
var capitalizationSources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
int top;
var phoneticSources = new Dictionary<string, (string Format, string Path)>(StringComparer.OrdinalIgnoreCase);
try
{
    args_ = ParseArgs(args);
    langs = Require("langs").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    numberbatch = Get("numberbatch");
    semanticOut = Get("semantic-out");
    phoneticOut = Get("phonetic-out");
    rarityOut = Get("rarity-out");
    profanityOut = Get("profanity-out");
    wordlistDir = Get("wordlists");
    lemmaDir = Get("lemmas");
    blocklistDir = Get("blocklists");
    allowlistDir = Get("allowlists");
    profanityListDir = Get("profanitylists");
    foreach (var entry in Get("wiktionary")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>())
    {
        var eq = entry.IndexOf('=');
        if (eq <= 0 || eq == entry.Length - 1)
            throw new ArgumentException($"--wiktionary entries are edition=path (the edition's language, e.g. de=.../de/raw-wiktextract-data.jsonl.gz), got '{entry}'");
        wiktionaryEditions.Add((entry[..eq].Trim().ToLowerInvariant(), entry[(eq + 1)..].Trim()));
    }
    // Meaning packs join each word to the English word it translates (a word and its translations
    // are one point), so their curation always takes English in, an English pack asked for or not:
    // a language's packs are then the same whichever languages are built with it.
    curated = semanticOut is not null && wiktionaryEditions.Any(e => e.Edition == "en") && !langs.Contains("en", StringComparer.OrdinalIgnoreCase)
        ? langs.Append("en").ToArray()
        : langs;
    top = Get("top") is { } t
        ? int.TryParse(t, out var parsed) && parsed > 0
            ? parsed
            : throw new ArgumentException($"--top must be a positive integer, got '{t}'")
        : 50_000;

    if (langs.Length == 0)
        throw new ArgumentException("--langs must name at least one language (e.g. --langs en,es)");
    if ((numberbatch is null) != (semanticOut is null))
        throw new ArgumentException("--numberbatch and --semantic-out go together: the semantic stage needs both");
    if (semanticOut is null && phoneticOut is null && rarityOut is null && profanityOut is null)
        throw new ArgumentException("nothing to build: give --numberbatch/--semantic-out (semantic packs), --phonetic-out (phonetic packs), --rarity-out (rarity packs) and/or --profanity-out (profanity packs)");
    if (profanityOut is not null && langs.Length > 1 && !profanityOut.Contains("{lang}"))
        throw new ArgumentException("--profanity-out must contain {lang} when building several languages — one pack per language (e.g. .../{lang}.txt)");
    if (rarityOut is not null && Get("wordlists") is null)
        throw new ArgumentException("--rarity-out ranks words from the frequency lists: give --wordlists too");
    if (rarityOut is not null && langs.Length > 1 && !rarityOut.Contains("{lang}"))
        throw new ArgumentException("--rarity-out must contain {lang} when building several languages — one pack per language (e.g. .../{lang}.txt)");
    if (numberbatch is not null && !File.Exists(numberbatch))
        throw new ArgumentException($"--numberbatch file not found: {numberbatch}");
    if (semanticOut is not null && langs.Length > 1 && !semanticOut.Contains("{lang}"))
        throw new ArgumentException("--semantic-out must contain {lang} when building several languages — one pack per language (e.g. .../{lang}.sempack)");
    if (phoneticOut is not null && langs.Length > 1 && !phoneticOut.Contains("{lang}"))
        throw new ArgumentException("--phonetic-out must contain {lang} when building several languages — one pack per language (e.g. .../{lang}.txt)");
    if (wordlistDir is not null && !Directory.Exists(wordlistDir))
        throw new ArgumentException($"--wordlists directory not found: {wordlistDir}");
    if (lemmaDir is not null && !Directory.Exists(lemmaDir))
        throw new ArgumentException($"--lemmas directory not found: {lemmaDir}");
    if (blocklistDir is not null && !Directory.Exists(blocklistDir))
        throw new ArgumentException($"--blocklists directory not found: {blocklistDir}");
    if (allowlistDir is not null && !Directory.Exists(allowlistDir))
        throw new ArgumentException($"--allowlists directory not found: {allowlistDir}");
    if (profanityListDir is not null && !Directory.Exists(profanityListDir))
        throw new ArgumentException($"--profanitylists directory not found: {profanityListDir}");
    foreach (var (edition, file) in wiktionaryEditions)
        if (!File.Exists(file))
            throw new ArgumentException($"--wiktionary file not found for the '{edition}' edition: {file}");

    foreach (var entry in Get("capitalization")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>())
    {
        var eq = entry.IndexOf('=');
        if (eq <= 0 || eq == entry.Length - 1)
            throw new ArgumentException($"--capitalization entries are lang=path (a Leipzig corpus archive, e.g. en=.../eng_news_2023_1M.tar.gz), got '{entry}'");
        var (lang, path) = (entry[..eq].Trim(), entry[(eq + 1)..].Trim());
        if (!curated.Contains(lang, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"--capitalization names '{lang}', which is not in --langs");
        if (Writing.CapitalizesNouns(lang))
            throw new ArgumentException($"--capitalization names '{lang}', which capitalizes every noun — a capital letter tells nothing there");
        if (!File.Exists(path))
            throw new ArgumentException($"--capitalization file not found for '{lang}': {path}");
        capitalizationSources[lang] = path;
    }
    if (profanityOut is not null && !wiktionaryEditions.Any(e => e.Edition == "en"))
        throw new ArgumentException("--profanity-out reads the English Wiktionary edition's tags (vulgar, offensive, slur): give --wiktionary en=...");
    if (capitalizationSources.Count > 0 && wiktionaryEditions.Count == 0)
        throw new ArgumentException("--capitalization needs --wiktionary: the words Wiktionary lists capitalized (Christmas, English) are what keeps them from being taken for names");
    if (capitalizationSources.Count > 0 && wordlistDir is null)
        throw new ArgumentException("--capitalization checks the frequency lists' words: give --wordlists too");
    // English curated for the translation points only: curated as in every other build, or the
    // points — and with them the packs — would depend on what this run happened to be given.
    if (!langs.Contains("en", StringComparer.OrdinalIgnoreCase) && curated.Contains("en"))
    {
        const string why = "meaning packs curate English too (a word and its translations are one point)";
        if (wordlistDir is not null && !File.Exists(Path.Combine(wordlistDir, "en_50k.txt")))
            throw new ArgumentException($"{why}: --wordlists needs en_50k.txt");
        if (lemmaDir is not null && !File.Exists(Path.Combine(lemmaDir, "lemmatization-en.txt")))
            throw new ArgumentException($"{why}: --lemmas needs lemmatization-en.txt");
        if (capitalizationSources.Count > 0 && !capitalizationSources.ContainsKey("en"))
            throw new ArgumentException($"{why}: give --capitalization en=... as well");
    }

    // Pronunciation sources: exactly one per requested language, each in its own format.
    foreach (var format in new[] { "ipa-dict", "wikipron" })
    {
        if (Get(format) is not { } list) continue;
        foreach (var entry in list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eq = entry.IndexOf('=');
            if (eq <= 0 || eq == entry.Length - 1)
                throw new ArgumentException($"--{format} entries are lang=path, got '{entry}'");
            var (lang, path) = (entry[..eq].Trim(), entry[(eq + 1)..].Trim());
            if (!langs.Contains(lang, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"--{format} names '{lang}', which is not in --langs");
            if (phoneticSources.ContainsKey(lang))
                throw new ArgumentException($"'{lang}' has more than one pronunciation source — give exactly one per language");
            if (!File.Exists(path))
                throw new ArgumentException($"--{format} file not found for '{lang}': {path}");
            phoneticSources[lang] = (format, path);
        }
    }
    if (phoneticOut is null && phoneticSources.Count > 0)
        throw new ArgumentException("--ipa-dict/--wikipron given without --phonetic-out");
    if (phoneticOut is not null && langs.Where(l => !phoneticSources.ContainsKey(l)).ToArray() is { Length: > 0 } missing)
        throw new ArgumentException($"--phonetic-out needs a pronunciation source (--ipa-dict or --wikipron) for every language; missing: {string.Join(", ", missing)}");
}
catch (ArgumentException e)
{
    Console.Error.WriteLine($"error: {e.Message}");
    Console.Error.WriteLine();
    PrintUsage();
    return 1;
}

var sw = Stopwatch.StartNew();
Console.OutputEncoding = System.Text.Encoding.UTF8;

// How far along the build is, for whoever is watching (the PackBuilder node shows it): each stage
// prints "[ 42%] what", the share of the work done before it, where work is what the stage costs
// by the measurements of 2026-11-07: the bytes it reads, by how long a byte takes it. (Most of the
// English edition is skipped unread; all of a language's own edition counts, tables included.)
const double EnglishEditionCost = 1.0, OwnEditionCost = 3.0, RunningTextCost = 0.4, NumberbatchCost = 0.5, WritingCost = 100_000_000;
static long SizeOf(string? path) => path is not null && File.Exists(path) ? new FileInfo(path).Length : 0;
double EditionWork(string edition, string path) => SizeOf(path) * (edition == "en" ? EnglishEditionCost : OwnEditionCost);
double workDone = 0;
double allWork = wiktionaryEditions.Sum(e => EditionWork(e.Edition, e.Path))
    + capitalizationSources.Values.Sum(SizeOf) * RunningTextCost
    + SizeOf(numberbatch) * NumberbatchCost
    + langs.Length * WritingCost;
void Stage(string what, double work)
{
    Console.WriteLine($"[{(int)(100 * workDone / Math.Max(1, allWork)),3}%] {what}");
    workDone += work;
}

// 0. The dictionary check: a word belongs to a language only if a Wiktionary edition lists it
//    (the English edition, or the language's own) in that language as a real word or one of its inflected forms — not only as a name (Quinn,
//    Judah), not only as a misspelling. The frequency lists then only RANK words; they never
//    decide what a word is. Only the frequency lists' words are looked up (the inflection tables
//    alone run to millions of forms).
var frequent = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase); // each frequency list's words, most frequent first
foreach (var lang in curated)
    if (wordlistDir is not null && Path.Combine(wordlistDir, $"{lang}_50k.txt") is var freqFile && File.Exists(freqFile))
        frequent[lang] = File.ReadLines(freqFile)
            .Select(line => (line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } p ? p[0] : "").ToLowerInvariant())
            .Where(IsWord)
            .Distinct()
            .ToList();
var frequentWords = frequent.ToDictionary(kv => kv.Key, kv => kv.Value.ToHashSet(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);

Dictionary<string, HashSet<string>>? dictionary = null;
Dictionary<string, HashSet<string>>? capitalizedWords = null;
Dictionary<string, HashSet<string>>? ownMeaning = null; // words with a meaning of their own (rosa, souris), though also a form of another word
Dictionary<string, HashSet<string>>? formsOnly = null;  // words the dictionary knows only as a form of another word (children, quererlo)
IReadOnlyList<(string English, string Language, string Word)>? translations = null; // dog: perro, chien
Dictionary<string, HashSet<string>>? profane = null;    // vulgar words and slurs (merde, cazzo)
if (wiktionaryEditions.Count > 0)
{
    Console.WriteLine($"reading the dictionary check from the Wiktionary editions [{string.Join(", ", wiktionaryEditions.Select(e => e.Edition))}] ...");
    var read = Wiktionary.ReadWords(wiktionaryEditions, curated, frequentWords,
        (edition, path) => Stage($"reading Wiktionary, {edition} edition", EditionWork(edition, path)));
    (dictionary, capitalizedWords, ownMeaning, formsOnly, translations, profane) = (read.Words, read.Capitalized, read.OwnMeaning, read.FormsOnly, read.Translations, read.Profane);
    Console.WriteLine($"  {string.Join(", ", curated.Select(l => $"{l}:{dictionary[l].Count:N0}"))} words in {sw.Elapsed.TotalSeconds:F0}s");
    var noWords = curated.Where(l => dictionary[l].Count == 0).ToArray();
    if (noWords.Length > 0)
    {
        Console.Error.WriteLine($"error: Wiktionary lists no words for [{string.Join(", ", noWords)}]. Nothing was written.");
        return 1;
    }
}
else
{
    Console.WriteLine("  no --wiktionary: words are not checked against a dictionary (names and other languages' words can slip in)");
}

// 0b. The capitalization check: running text writes names capitalized almost always — in a
//     million news sentences, john is lowercase 0.06% of the time, mike 0.4% — while words have a
//     lowercase life of their own, even surnames that are words (Portuguese machado, an axe: 2.8%).
//     A word that running text writes in lowercase less than 0.5% of the time (seen at least 50
//     times; fewer is too little to judge) is taken for a name — unless its capitalized spelling
//     is a word in its own right (Christmas, English, Monday; see Wiktionary.ReadWords). This
//     catches the names behind a rare dictionary word: john (a toilet), tom (a male cat), mike (a
//     microphone). Not for languages that capitalize every noun.
const double LowercaseShare = 0.005;
const long Sightings = 50;
var writtenAsNames = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
foreach (var (lang, path) in capitalizationSources)
{
    if (!frequentWords.TryGetValue(lang, out var words)) continue;
    Stage($"reading running text, {lang}", SizeOf(path) * RunningTextCost);
    Console.WriteLine($"  [{lang}] reading how running text writes each word, from {path} ...");
    var counts = Capitalization.Read(path, words);
    var names = new HashSet<string>(StringComparer.Ordinal);
    foreach (var (word, (lowercase, capitalized)) in counts)
        if (lowercase + capitalized >= Sightings && lowercase < LowercaseShare * (lowercase + capitalized) && !capitalizedWords![lang].Contains(word))
            names.Add(word);
    writtenAsNames[lang] = names;
    Console.WriteLine($"  [{lang}] capitalization check: {names.Count:N0} words running text writes as names, e.g. {string.Join(", ", frequent[lang].Where(names.Contains).Take(25))}");
}

// 0c. The allowlists: words the checks get wrong, kept whatever they say — Russian рождество
//     (Christmas) is written capitalized in news, so the capitalization check takes it for a
//     name. Each list applies to its own language only.
var allowlists = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
if (allowlistDir is not null)
    foreach (var lang in curated)
    {
        var allowFile = Path.Combine(allowlistDir, $"{lang}.txt");
        if (!File.Exists(allowFile))
        {
            Console.WriteLine($"  [{lang}] no allowlist at {allowFile}");
            continue;
        }
        allowlists[lang] = File.ReadLines(allowFile)
            .Select(line => line.Trim().ToLowerInvariant())
            .Where(word => word.Length > 0 && !word.StartsWith('#'))
            .ToHashSet(StringComparer.Ordinal);
        Console.WriteLine($"  [{lang}] allowlist: {allowlists[lang].Count:N0} {(allowlists[lang].Count == 1 ? "word" : "words")} kept whatever the checks say");
    }

bool InDictionary(string lang, string word)
{
    var lower = word.ToLowerInvariant();
    if (allowlists.TryGetValue(lang, out var allowed) && allowed.Contains(lower)) return true;
    return (dictionary is null || dictionary[lang].Contains(lower))
        && !(writtenAsNames.TryGetValue(lang, out var names) && names.Contains(lower));
}

// 1. Per-language curation: the vocabulary (top-N frequent minus inflected forms), the blocklist
//    and the profanity list.
Dictionary<string, ISet<string>>? vocabularies = wordlistDir is null ? null : new(StringComparer.OrdinalIgnoreCase);
var blocklists = new Dictionary<string, ISet<string>>(StringComparer.OrdinalIgnoreCase);
var profanityLists = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
foreach (var lang in curated)
{
    if (vocabularies is not null)
    {
        var freqFile = Path.Combine(wordlistDir!, $"{lang}_50k.txt");
        if (!File.Exists(freqFile))
        {
            Console.WriteLine($"  [{lang}] no wordlist at {freqFile} — keeping ALL {lang} words");
        }
        else
        {
            var vocabulary = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var notWords = new List<string>(); // frequent, but not a word of this language per the dictionary check
            foreach (var line in File.ReadLines(freqFile))
            {
                if (vocabulary.Count >= top) break;
                var word = line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } p ? p[0] : "";
                if (!IsWord(word)) continue;
                if (InDictionary(lang, word)) vocabulary.Add(word);
                else notWords.Add(word);
            }
            if (dictionary is not null)
                Console.WriteLine($"  [{lang}] dictionary check: {notWords.Count:N0} frequent non-words left out, e.g. {string.Join(", ", notWords.Take(25))}");
            int beforeLemma = vocabulary.Count;
            if (beforeLemma < top)
                Console.WriteLine($"  [{lang}] note: wordlist yields only {beforeLemma:N0} usable words — below --top {top:N0}; a longer frequency list would widen the vocabulary");

            // Lemma filter: drop words that are inflected forms of ANOTHER word (kittens, yelled,
            // colors...; irregulars like mice/went too). A word that is ALSO a lemma in its own
            // right stays — e.g. German "Feuer" (noun) is a form of "feuern" (verb) but must survive
            // — and so does a word the dictionary gives a meaning of its own as a thing, quality
            // or manner, which the lemma list does not know: Italian rosa (a rose, also a form of
            // rodere, to gnaw), triste, tardi; French souris (a mouse, also "I smile"); Spanish
            // mojado (wet).
            var spared = ownMeaning?[lang];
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
                    if (!form.Equals(lemma, StringComparison.OrdinalIgnoreCase) && !lemmas.Contains(form)
                        && !(spared is not null && spared.Contains(form.ToLowerInvariant())))
                        vocabulary.Remove(form);
            }
            else
            {
                Console.WriteLine($"  [{lang}] no lemma list — inflected forms stay in the vocabulary");
            }
            // And the forms the lemma list does not know, which the dictionary knows only as a form
            // of another word (children; Spanish quererlo, querer with a pronoun attached).
            if (formsOnly is not null)
                vocabulary.RemoveWhere(word => formsOnly[lang].Contains(word.ToLowerInvariant())
                    && !(allowlists.TryGetValue(lang, out var allowed) && allowed.Contains(word.ToLowerInvariant())));

            vocabularies[lang] = vocabulary;
            Console.WriteLine($"  [{lang}] vocabulary: {vocabulary.Count:N0} words (top {top:N0} frequent, {beforeLemma - vocabulary.Count:N0} inflected forms removed)");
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
            if (allowlists.TryGetValue(lang, out var allowed) && vetoed.FirstOrDefault(allowed.Contains) is { } both)
            {
                Console.Error.WriteLine($"error: '{both}' is on both the {lang} blocklist and the {lang} allowlist — decide which. Nothing was written.");
                return 1;
            }
        }
        else
        {
            Console.WriteLine($"  [{lang}] no blocklist at {blockFile}");
        }
    }

    // Profanity list: the profane words the dictionary's tags miss (bitch, dyke), for this
    // language's profanity pack only — the vocabulary keeps them, as it keeps every profane word.
    if (profanityListDir is not null && profanityOut is not null && langs.Contains(lang, StringComparer.OrdinalIgnoreCase))
    {
        var listFile = Path.Combine(profanityListDir, $"{lang}.txt");
        if (File.Exists(listFile))
        {
            var listed = File.ReadLines(listFile)
                .Select(line => line.Trim().ToLowerInvariant())
                .Where(word => word.Length > 0 && !word.StartsWith('#'))
                .ToHashSet(StringComparer.Ordinal);
            profanityLists[lang] = listed;
            Console.WriteLine($"  [{lang}] profanity list: {listed.Count:N0} words");
            if (allowlists.TryGetValue(lang, out var allowed) && listed.FirstOrDefault(allowed.Contains) is { } both)
            {
                Console.Error.WriteLine($"error: '{both}' is on both the {lang} profanity list and the {lang} allowlist — decide which. Nothing was written.");
                return 1;
            }
        }
        else
        {
            Console.WriteLine($"  [{lang}] no profanity list at {listFile}");
        }
    }
}

// 2. Pronunciations (fast, so first: a failure here costs nothing). The same curation as the
//    packs, one reading per word, spelled as the curated vocabulary spells it (lowercase; ё,
//    optional in Russian writing, matched as е when the vocabulary writes е). Where a source
//    has several candidates for one word, the closest spelling wins — identical, then
//    case-folded, then ё-folded (German "weg" /vɛk/ over "Weg" /veːk/) — and among that
//    spelling's variant pronunciations the CONSENSUS one: the variant closest to all the others
//    (WikiPron lists variants alphabetically, so "first" would often be a regional one); ties
//    keep the source's order.
Dictionary<string, SortedDictionary<string, string>>? pronunciations = null;
if (phoneticOut is not null)
{
    pronunciations = new(StringComparer.OrdinalIgnoreCase);
    foreach (var lang in langs)
    {
        var (format, path) = phoneticSources[lang];
        var raw = format == "wikipron" ? PhoneticSources.ReadWikiPron(path) : PhoneticSources.ReadIpaDict(path);
        var vocabulary = vocabularies is not null && vocabularies.TryGetValue(lang, out var a) ? a : null;
        var vetoed = blocklists.TryGetValue(lang, out var b) ? b : null;
        var candidates = new SortedDictionary<string, (int Rank, List<string> Ipas)>(StringComparer.Ordinal);
        int read = 0;
        foreach (var (word, ipa) in raw)
        {
            read++;
            var lower = word.ToLowerInvariant();
            var folded = lower.Replace('ё', 'е');
            foreach (var (spelling, rank) in new[] { (lower, word == lower ? 0 : 1), (folded, 2) })
            {
                if (rank == 2 && (vocabulary is null || folded == lower)) continue; // the fold only meets the vocabulary's spelling
                if (!IsWord(spelling) || (vocabulary is not null && !vocabulary.Contains(spelling))) continue;
                if (!InDictionary(lang, spelling)) continue;
                if (vetoed is not null && vetoed.Contains(spelling)) continue;
                if (!candidates.TryGetValue(spelling, out var current) || rank < current.Rank)
                    candidates[spelling] = current = (rank, new List<string>());
                if (rank == current.Rank && !current.Ipas.Contains(ipa))
                    current.Ipas.Add(ipa);
            }
        }
        var kept = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (spelling, (_, ipas)) in candidates)
            kept[spelling] = Consensus(ipas);
        pronunciations[lang] = kept;
        var coverage = vocabulary is not null ? $", {100.0 * kept.Count / Math.Max(1, vocabulary.Count):F0}% of the vocabulary" : "";
        Console.WriteLine($"  [{lang}] pronunciations: {kept.Count:N0} words from {read:N0} {format} entries{coverage}");
    }

    var noSound = langs.Where(l => pronunciations[l].Count == 0).ToArray();
    if (noSound.Length > 0)
    {
        Console.Error.WriteLine($"error: no pronunciations survived curation for [{string.Join(", ", noSound)}] — wrong source " +
            "file for that language, or a wordlist that does not match it. Nothing was written.");
        return 1;
    }
}

// 2b. Rarity: each language's whole frequency list, most common first, cleaned like every word
//     (lowercase, letters only, that language's blocklist), each word ranked once. No frequency
//     cut and no lemma filter — a ranking must rank inflected forms too, or "cats" would count
//     as the rarest of words.
Dictionary<string, List<string>>? rankings = null;
if (rarityOut is not null)
{
    rankings = new(StringComparer.OrdinalIgnoreCase);
    foreach (var lang in langs)
    {
        var freqFile = Path.Combine(wordlistDir!, $"{lang}_50k.txt");
        if (!File.Exists(freqFile))
        {
            Console.Error.WriteLine($"error: --rarity-out needs a frequency list for every language; missing {freqFile}. Nothing was written.");
            return 1;
        }
        var vetoed = blocklists.TryGetValue(lang, out var b) ? b : null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ranked = new List<string>();
        foreach (var line in File.ReadLines(freqFile))
        {
            var word = (line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } p ? p[0] : "").ToLowerInvariant();
            if (IsWord(word) && InDictionary(lang, word) && (vetoed is null || !vetoed.Contains(word)) && seen.Add(word))
                ranked.Add(word);
        }
        if (ranked.Count == 0)
        {
            Console.Error.WriteLine($"error: no words survived for [{lang}] in {freqFile}. Nothing was written.");
            return 1;
        }
        rankings[lang] = ranked;
        Console.WriteLine($"  [{lang}] rarity: {ranked.Count:N0} ranked words");
    }
}

// 2c. Profanity: the vocabulary's vulgar words and slurs — those whose main sense, or every
//     sense, the English edition tags vulgar, offensive or a slur — and every word of the
//     language's profanity list, which the tags miss (bitch opens as a female dog, dyke as an
//     embankment), for a navigator to avoid. A word on the language's allowlist is never profane
//     (Italian casino opens as "brothel", yet is an everyday word); a blocklisted word is in no
//     pack anyway.
Dictionary<string, List<string>>? profanity = null;
if (profanityOut is not null)
{
    profanity = new(StringComparer.OrdinalIgnoreCase);
    foreach (var lang in langs)
    {
        IEnumerable<string> words = vocabularies is not null && vocabularies.TryGetValue(lang, out var v) ? v : dictionary![lang];
        var vetoed = blocklists.TryGetValue(lang, out var b) ? b : null;
        var allowed = allowlists.TryGetValue(lang, out var a) ? a : null;
        var listed = profanityLists.TryGetValue(lang, out var l) ? l : new HashSet<string>();
        profanity[lang] = words.Select(w => w.ToLowerInvariant()).Where(w => profane![lang].Contains(w))
            .Concat(listed)
            .Where(w => (allowed is null || !allowed.Contains(w)) && (vetoed is null || !vetoed.Contains(w)))
            .Distinct()
            .OrderBy(w => w, StringComparer.Ordinal)
            .ToList();
        Console.WriteLine($"  [{lang}] profanity: {profanity[lang].Count:N0} words, e.g. {string.Join(", ", profanity[lang].Take(12))}");
    }
}

// 3. Semantic: one pass over the Numberbatch source, every requested language's readings, each
//    kept as a (spelling, language) pair — nothing resolves across languages.
Dictionary<string, WordVectors>? perLanguage = null;
if (numberbatch is not null)
{
    Stage("reading Numberbatch", SizeOf(numberbatch) * NumberbatchCost);
    Console.WriteLine($"loading vectors from {numberbatch} ...");
    // The vocabularies already passed the dictionary check; without frequency lists, the
    // dictionary itself is the vocabulary.
    var vocabularyByLanguage = vocabularies?.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase)
        ?? dictionary?.ToDictionary(kv => kv.Key, kv => (ISet<string>)kv.Value, StringComparer.OrdinalIgnoreCase);
    // Numberbatch writes ß as ss (heiss for heiß, weiss for weiß): each word is looked up by that
    // spelling and kept under its own. Where the vocabulary has both (heiß, and the Swiss heiss),
    // the more frequent one names the word.
    var respelled = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
    if (vocabularyByLanguage is not null)
        foreach (var (lang, words) in vocabularyByLanguage.ToList())
        {
            if (!words.Any(w => w.Contains('ß'))) continue;
            var order = frequent.TryGetValue(lang, out var f) ? f.Select((w, i) => (w, i)).ToDictionary(x => x.w, x => x.i) : new();
            var spelling = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var word in words.OrderBy(w => order.TryGetValue(w, out var i) ? i : int.MaxValue))
                spelling.TryAdd(word.Replace("ß", "ss"), word);
            respelled[lang] = spelling;
            vocabularyByLanguage[lang] = spelling.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    var vectors = SemanticSources.ReadNumberbatch(numberbatch, curated, wordsByLanguage: vocabularyByLanguage, excludeByLanguage: blocklists);

    perLanguage = curated.ToDictionary(l => l, _ => new WordVectors(), StringComparer.OrdinalIgnoreCase);
    for (int row = 0; row < vectors.Count; row++)
        if (perLanguage.TryGetValue(vectors.LanguageAt(row), out var store))
        {
            var word = vectors.WordAt(row);
            if (respelled.TryGetValue(vectors.LanguageAt(row), out var spelling) && spelling.TryGetValue(word, out var own)) word = own;
            store.Add(word, vectors.LanguageAt(row), vectors.RawVector(row));
        }
    Console.WriteLine($"  {vectors.Count:N0} readings in {sw.Elapsed.TotalSeconds:F0}s " +
        $"({string.Join(", ", curated.Select(l => $"{l}:{perLanguage[l].Count:N0}"))})");

    // Fail loudly instead of writing a useless pack: every requested language must have data.
    var empty = curated.Where(l => perLanguage[l].Count == 0).ToArray();
    if (empty.Length > 0)
    {
        Console.Error.WriteLine($"error: no vectors found for [{string.Join(", ", empty)}] in {numberbatch} — wrong source file, " +
            "or a language Numberbatch does not cover. Nothing was written.");
        return 1;
    }

    // 3b. A word and its translations are one point (perro, chien and dog). The dictionary says
    //     which words translate which English word (its first sense's translations); each word
    //     joins the English word it sits closest to among those, when it already sits near it
    //     (within 0.3 — a translation of another sense, peace ~ Ruhe "quiet", keeps its own place).
    //     The point is named by that English word; English words name their own.
    const float TranslationReach = 0.3f;
    if (translations is not null && perLanguage.TryGetValue("en", out var english))
    {
        var joins = new Dictionary<(string Language, string Word), (string English, float Distance)>();
        foreach (var (englishWord, lang, word) in translations)
        {
            if (!perLanguage.TryGetValue(lang, out var store) || english.Rows(englishWord) is not { } e || store.Rows(word) is not { } w) continue;
            float distance = WordVectors.CosineToDistance(WordVectors.Dot(english.RawVector(e[0]), store.RawVector(w[0])));
            if (distance < TranslationReach && (!joins.TryGetValue((lang, word), out var join) || distance < join.Distance))
                joins[(lang, word)] = (englishWord, distance);
        }
        foreach (var lang in curated)
        {
            var store = perLanguage[lang];
            var withPoints = new WordVectors();
            for (int row = 0; row < store.Count; row++)
            {
                var word = store.WordAt(row);
                var point = lang == "en" ? word : joins.TryGetValue((lang, word), out var join) ? join.English : null;
                withPoints.Add(word, lang, store.RawVector(row), point);
            }
            perLanguage[lang] = withPoints;
        }
        Console.WriteLine($"  translations: {joins.Count:N0} words share their point with an English word " +
            $"({string.Join(", ", langs.Where(l => l != "en").Select(l => $"{l}:{joins.Keys.Count(k => k.Language == l):N0}"))})");
    }
    else if (translations is not null)
        Console.WriteLine("  translations: no English vectors, so no word can join the English word it translates");
}

// 4. Write: the requested packs (semantic, phonetic, rarity, profanity) for every language, into
//    folders made as needed.
foreach (var output in new[] { semanticOut, rarityOut, profanityOut, phoneticOut }.OfType<string>())
    foreach (var lang in langs)
        if (Path.GetDirectoryName(Path.GetFullPath(output.Replace("{lang}", lang))) is { } folder)
            Directory.CreateDirectory(folder);
foreach (var lang in langs)
{
    Stage($"writing the {lang} packs", WritingCost);
    if (perLanguage is not null)
    {
        sw.Restart();
        var store = perLanguage[lang];
        var path = semanticOut!.Replace("{lang}", lang);
        SemanticPack.Save(path, store, new IvfIndex(store));
        Credits.Write(path, "semantic", lang, SourcesOf("semantic", lang));
        Console.WriteLine($"  [{lang}] saved {path} ({new FileInfo(path).Length / (1024.0 * 1024.0):F0} MB, {store.Count:N0} words) in {sw.Elapsed.TotalSeconds:F1}s");
    }
    if (rankings is not null)
    {
        var path = rarityOut!.Replace("{lang}", lang);
        RarityPack.Save(path, lang, rankings[lang]);
        Credits.Write(path, "rarity", lang, SourcesOf("rarity", lang));
        Console.WriteLine($"  [{lang}] saved {path} ({rankings[lang].Count:N0} words)");
    }
    if (profanity is not null)
    {
        var path = profanityOut!.Replace("{lang}", lang);
        ProfanityPack.Save(path, lang, profanity[lang]);
        Credits.Write(path, "profanity", lang, SourcesOf("profanity", lang));
        Console.WriteLine($"  [{lang}] saved {path} ({profanity[lang].Count:N0} words)");
    }
    if (pronunciations is not null)
    {
        var path = phoneticOut!.Replace("{lang}", lang);
        PhoneticPack.Save(path, lang, pronunciations[lang].Select(kv => (kv.Key, kv.Value)));
        Credits.Write(path, "phonetic", lang, SourcesOf("phonetic", lang));
        Console.WriteLine($"  [{lang}] saved {path} ({pronunciations[lang].Count:N0} words)");
    }
}
return 0;

// The datasets a pack was built from, and the files of each this run read, for its credits.
// Meaning packs are curated with English too (the translation points), so English's files count.
List<Credits.Source> SourcesOf(string kind, string lang)
{
    var curatedFor = kind == "semantic" && curated.Contains("en") ? new[] { lang, "en" }.Distinct().ToArray() : new[] { lang };
    var sources = new List<Credits.Source>();
    void Add(Credits.Dataset dataset, IEnumerable<string?> files)
    {
        var present = files.OfType<string>().Where(File.Exists).Distinct().ToList();
        if (present.Count > 0) sources.Add(new Credits.Source(dataset, present));
    }
    if (kind == "semantic") Add(Credits.Dataset.Numberbatch, new[] { numberbatch });
    if (kind == "phonetic" && phoneticSources.TryGetValue(lang, out var sound))
        Add(sound.Format == "ipa-dict" ? Credits.Dataset.IpaDict : Credits.Dataset.WikiPron, new[] { sound.Path });
    // A language's words are decided by the English edition and its own (Wiktionary.ReadWords).
    Add(Credits.Dataset.Wiktionary, wiktionaryEditions.Where(e => e.Edition == "en" || curatedFor.Contains(e.Edition)).Select(e => e.Path));
    Add(Credits.Dataset.FrequencyWords, curatedFor.Select(l => wordlistDir is null ? null : Path.Combine(wordlistDir, $"{l}_50k.txt")));
    if (kind != "rarity") // a ranking ranks inflected forms too: no lemma filter
        Add(Credits.Dataset.LemmaLists, curatedFor.Select(l => lemmaDir is null ? null : Path.Combine(lemmaDir, $"lemmatization-{l}.txt")));
    Add(Credits.Dataset.Leipzig, curatedFor.Select(l => capitalizationSources.TryGetValue(l, out var corpus) ? corpus : null));
    Add(Credits.Dataset.OurLists, curatedFor.SelectMany(l => new[]
    {
        blocklistDir is null ? null : Path.Combine(blocklistDir, $"{l}.txt"),
        allowlistDir is null ? null : Path.Combine(allowlistDir, $"{l}.txt"),
        kind == "profanity" && profanityListDir is not null ? Path.Combine(profanityListDir, $"{l}.txt") : null,
    }));
    return sources;
}

// A vocabulary word: two or more letters, nothing else (no digits, hyphens, apostrophes).
static bool IsWord(string word) => word.Length > 1 && word.All(char.IsLetter);

// The variant with the smallest total phonetic distance to the others (the medoid); ties keep
// the earliest. One or two variants: the first.
static string Consensus(List<string> ipas)
{
    if (ipas.Count <= 2) return ipas[0];
    int best = 0;
    float bestTotal = float.PositiveInfinity;
    for (int i = 0; i < ipas.Count; i++)
    {
        float total = 0;
        for (int j = 0; j < ipas.Count; j++)
            if (i != j) total += PhoneticDistance.Between(ipas[i], ipas[j]);
        if (total < bestTotal) (best, bestTotal) = (i, total);
    }
    return ipas[best];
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
        PackBuilder — build each language's packs: a semantic pack (.sempack) from ConceptNet
        Numberbatch, a phonetic pack (.txt) from ipa-dict / WikiPron, a rarity pack (.txt) from
        the frequency lists and/or a profanity pack (.txt) from Wiktionary, with one shared
        curation (docs/DATA.md).

        Usage:
          dotnet run --project tools/PackBuilder -c Release -- \
            --langs en,es,de,fr,it,ru,pt \
            --wordlists src/Data/sources/wordlists \
            --lemmas src/Data/sources/lemmas \
            --blocklists tools/PackBuilder/blocklists \
            --allowlists tools/PackBuilder/allowlists \
            --profanitylists tools/PackBuilder/profanitylists \
            --top 50000 \
            --numberbatch src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
            --semantic-out src/Data/processed/semantic/{lang}.sempack \
            --ipa-dict en=src/Data/sources/ipa-dict/en_US.txt,de=src/Data/sources/ipa-dict/de.txt,... \
            --wikipron it=...ita_latn_broad.tsv,ru=...rus_cyrl_narrow.tsv,pt=...por_latn_bz_broad.tsv \
            --phonetic-out src/Data/processed/phonetic/{lang}.txt \
            --rarity-out src/Data/processed/rarity/{lang}.txt \
            --profanity-out src/Data/processed/profanity/{lang}.txt \
            --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=...,de=...,fr=...,it=...,ru=...,pt=... \
            --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=...,fr=...,it=...,ru=...,pt=...

        Required:
          --langs <l1,l2,..>      languages to build (an unordered selection)

        Semantic packs (both or neither):
          --numberbatch <file>    Numberbatch text file, plain or .gz as published
          --semantic-out <path>   pack path; must contain {lang} when building several languages

        Phonetic packs (--phonetic-out needs a source for EVERY language in --langs):
          --ipa-dict <l=file,..>  open-dict-data/ipa-dict files ("word<TAB>/ipa/, /ipa2/")
          --wikipron <l=file,..>  WikiPron scrapes ("word<TAB>p h o n e s")
          --phonetic-out <path>   pack path; must contain {lang} when building several languages

        Rarity packs (word rankings for the Rarity affinity, from --wordlists):
          --rarity-out <path>     pack path; must contain {lang} when building several languages

        Profanity packs (vulgar words and slurs for a navigator to avoid; needs --wiktionary en=):
          --profanity-out <path>  pack path; must contain {lang} when building several languages.
                                A word is profane when the English edition tags its main sense,
                                or every sense, vulgar, offensive or a slur, or when the
                                language's profanity list names it; an allowlisted word never is

        Curation, shared by every output (per-language files; a missing one is reported):
          --wordlists <dir>     <lang>_50k.txt frequency lists (hermitdave/FrequencyWords);
                                missing = keep ALL of that language's words (an error with
                                --rarity-out)
          --lemmas <dir>        lemmatization-<lang>.txt (michmech/lemmatization-lists);
                                missing = inflected forms stay
          --blocklists <dir>    <lang>.txt, one vetoed word per line (# comments) — vetoes
                                apply to that language only
          --allowlists <dir>    <lang>.txt, one word per line (# comments) kept whatever the
                                dictionary and capitalization checks say, and never profane —
                                for that language only; a word on both lists is an error
          --profanitylists <dir>  <lang>.txt, one profane word per line (# comments) that the
                                tags miss, for that language's profanity pack only; a word also
                                on the allowlist is an error
          --wiktionary <e=file,..>  Wiktionary extracts, edition=file (kaikki.org, .jsonl or
                                .jsonl.gz): a word stays only if the English edition (en=) or
                                the language's own edition lists it in that language as a real
                                word or one of its inflected forms — not only a name, a letter
                                or a misspelling (for English words, not only a nonstandard or
                                dialect spelling)
          --capitalization <l=file,..>  Leipzig corpus archives, lang=file (.tar.gz as published):
                                a word running text writes in lowercase less than 0.5% of the
                                time is taken for a name, unless its capitalized spelling is a
                                word in its own right (Christmas, English). Needs --wiktionary
                                and --wordlists; not for German
          --top <n>             frequency cut per language (default 50000). NOTE: capped by how
                                many of the wordlist's words pass the checks — of a _50k list
                                about 33,000-43,000, so 50000 already keeps them all.
        """);
}
