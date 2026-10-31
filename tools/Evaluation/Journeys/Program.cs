using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using VLPath = VL.Lib.IO.Path;

// Journeys — every evaluation pair (pairs.tsv) traveled the way the library travels it by default,
// in meaning, sound and spelling, each language alone and all seven together (spelling: alone).
// Writes one JSON line per journey, with what it measures, and prints per space and setting the
// words between, how many go straight to the goal or end in a jump, the share of rare words, the
// language switches, the time per journey (one at a time) and a fingerprint of every path: the
// same fingerprint before and after a change means it changed no journey. See README.md.
Console.OutputEncoding = Encoding.UTF8;

string? output = null, data = null;
var spaces = new HashSet<string> { "meaning", "sound", "spelling" };
bool avoid = false;
float everyday = 0f;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--spaces": spaces = args[++i].Split(',').ToHashSet(); break;
        case "--data": data = args[++i]; break;
        case "--avoid": avoid = true; break;
        case "--everyday": everyday = float.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        case "--help" or "-h": Usage(); return 0;
        default:
            if (args[i].StartsWith("--") || output is not null) { Usage(); return 1; }
            output = args[i];
            break;
    }
}
if (output is null) { Usage(); return 1; }
data ??= Find(Path.Combine("src", "Data", "processed")) ?? throw new DirectoryNotFoundException("src/Data/processed not found: give --data");
string pairsFile = Path.Combine(AppContext.BaseDirectory, "pairs.tsv");

string[] langs = { "en", "es", "de", "fr", "it", "ru", "pt" };
string Pack(string kind, string lang) => Path.Combine(data, kind, lang + (kind == "semantic" ? ".sempack" : ".txt"));
IReadOnlyList<VLPath> Packs(string kind, IEnumerable<string> ls) => ls.Select(l => new VLPath(Pack(kind, l))).ToArray();

var pairs = File.ReadLines(pairsFile).Select(l => l.Split('\t'))
    .Select(p => (Group: p[0], LangA: p[1], LangB: p[2], A: p[3], B: p[4])).ToList();
// A word is rare beyond the 20,000 most common of each of its languages (rarity packs, most common first).
var rank = langs.ToDictionary(l => l, l => File.ReadLines(Pack("rarity", l)).Select((line, i) => (Word: line.Split('\t')[0], Rank: i + 1))
    .GroupBy(x => x.Word).ToDictionary(g => g.Key, g => g.Min(x => x.Rank)));
var profanity = avoid ? Profanity.Load(Packs("profanity", langs)) : null;
var rarity = everyday > 0f ? Rarity.Load(Packs("rarity", langs)) : null;

Navigator Make(ISpace space) => new(new[]
{
    new SpaceOptions(space, Affinities: rarity is null ? null : new[] { new WeightedAffinity(rarity, everyday) }),
}, profanity);

var runs = new List<(string Space, string Setting, Func<string, ISpace> SpaceFor)>();
if (spaces.Contains("meaning"))
{
    var alone = langs.ToDictionary(l => l, l => (ISpace)Semantic.Load(Packs("semantic", new[] { l })));
    var all = Semantic.Load(Packs("semantic", langs));
    runs.Add(("meaning", "alone", l => alone[l]));
    runs.Add(("meaning", "all seven", _ => all));
}
if (spaces.Contains("sound"))
{
    var alone = langs.ToDictionary(l => l, l => (ISpace)Phonetic.Load(Packs("phonetic", new[] { l })));
    var all = Phonetic.Load(Packs("phonetic", langs));
    runs.Add(("sound", "alone", l => alone[l]));
    runs.Add(("sound", "all seven", _ => all));
}
if (spaces.Contains("spelling"))
{
    var alone = langs.ToDictionary(l => l, l => (ISpace)new Orthographic(Semantic.Load(Packs("semantic", new[] { l })).Elements));
    runs.Add(("spelling", "alone", l => alone[l]));
}

using var writer = new StreamWriter(output, false, new UTF8Encoding(false));
foreach (var (spaceName, setting, spaceFor) in runs)
{
    var navigators = new Dictionary<ISpace, Navigator>();
    var fingerprint = new StringBuilder();
    var stats = new List<(int Between, bool Straight, bool Jump, int Rare, int Switches)>();
    long ticks = 0;
    foreach (var p in pairs)
    {
        if (setting == "alone" && p.LangA != p.LangB) continue;
        var space = spaceFor(p.LangA);
        if (space is ILanguageAware known && (known.LanguagesOf(p.A).Count == 0 || known.LanguagesOf(p.B).Count == 0)) continue;
        if (!navigators.TryGetValue(space, out var navigator)) navigators[space] = navigator = Make(space);

        var sw = Stopwatch.StartNew();
        var path = navigator.Travel(Route.Between(p.A, p.B));
        ticks += sw.ElapsedTicks;

        var steps = path.Zip(path.Skip(1), space.Distance).ToArray();
        var between = path.Skip(1).Take(path.Count - 2).ToList();
        IReadOnlyList<string> LanguagesOf(string w) => space is ILanguageAware aware ? aware.LanguagesOf(w) : new[] { p.LangA };
        int rare = between.Count(w => LanguagesOf(w).Select(l => rank.TryGetValue(l, out var r) && r.TryGetValue(w, out var n) ? n : int.MaxValue)
            .DefaultIfEmpty(int.MaxValue).Min() > 20000);
        int switches = space is ILanguageAware ? path.Zip(path.Skip(1), (x, y) => LanguagesOf(x).Intersect(LanguagesOf(y)).Any() ? 0 : 1).Sum() : 0;
        bool jump = steps.Length > 0 && steps[^1] > 0.5f;
        stats.Add((between.Count, path.Count == 2, jump, rare, switches));
        fingerprint.AppendLine($"{p.A}\t{p.B}\t{string.Join(" ", path)}");
        writer.WriteLine(JsonSerializer.Serialize(new
        {
            space = spaceName, setting, group = p.Group, lang = p.LangA == p.LangB ? p.LangA : "mixed",
            from = p.A, to = p.B, path, between = between.Count, rare, switches,
            last = Math.Round(steps.LastOrDefault(), 3), largest = Math.Round(steps.DefaultIfEmpty(0f).Max(), 3),
        }));
    }
    if (stats.Count == 0) continue;
    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint.ToString())))[..12];
    int words = stats.Sum(s => s.Between);
    Console.WriteLine($"{spaceName,-8} {setting,-9} {stats.Count,4} journeys · {stats.Average(s => s.Between),4:F1} words between · " +
        $"{stats.Count(s => s.Straight),3} straight to the goal · {stats.Count(s => s.Jump),3} end in a jump · " +
        $"rare {stats.Sum(s => s.Rare) / (double)Math.Max(1, words),4:P0} · switches {stats.Average(s => s.Switches),3:F1} · " +
        $"{TimeSpan.FromTicks(ticks * TimeSpan.TicksPerSecond / Stopwatch.Frequency).TotalMilliseconds / stats.Count,5:F0} ms each · paths {hash}");
}
return 0;

static void Usage() => Console.WriteLine("""
    Journeys — travel every evaluation pair the library's default way and measure it (tools/Evaluation/README.md).

    Usage: dotnet run --project tools/Evaluation/Journeys -c Release -- <out.jsonl> [options]
      --spaces <list>    meaning,sound,spelling (default: all three)
      --avoid            avoid profane words (the profanity packs)
      --everyday <w>     prefer everyday words with this weight (the rarity packs), e.g. 0.3
      --data <folder>    the built packs (default: src/Data/processed, found from the current folder up)
    """);

static string? Find(string relative)
{
    for (var dir = Directory.GetCurrentDirectory(); dir is not null; dir = Path.GetDirectoryName(dir))
        if (Directory.Exists(Path.Combine(dir, relative))) return Path.Combine(dir, relative);
    return null;
}
