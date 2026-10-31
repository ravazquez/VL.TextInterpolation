using System.Diagnostics;
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using VL.TextInterpolation;

// A quick look at the library on the real data: meaning journeys for close pairs, distant pairs
// and antonym traps, the register dial, waypoints, a poem, and sound walked and along its line.
// Falls back to the alphabet smoke test when no pack is present.

var packPath = FindPack();
if (packPath is null)
{
    Console.WriteLine("No en.sempack found — running the alphabet smoke test instead.");
    var lerp = new TextLerp("hello", "world", new Navigator(Ordinal.Alphabet("en")));
    for (int i = 0; i <= 8; i++)
        Console.WriteLine($"{i / 8f:F2}: {lerp.Sample(i / 8f).Text}");
    return;
}

Console.WriteLine($"pack: {packPath}");
var sw = Stopwatch.StartNew();
var pack = SemanticPack.Load(packPath);
Console.WriteLine($"loaded {pack.Vectors.Count:N0} words in {sw.Elapsed.TotalSeconds:F1}s");

var meaning = new Semantic(pack.Vectors, pack.Index);
Console.WriteLine();

var pairs = new (string From, string To, string Kind)[]
{
    ("cat", "dog", "close"),
    ("king", "queen", "close"),
    ("coffee", "tea", "close"),
    ("pencil", "ocean", "medium"),
    ("mountain", "telephone", "medium"),
    ("house", "cat", "medium"),
    ("winter", "music", "distant"),
    ("war", "breakfast", "distant"),
    ("day", "night", "antonym"),
    ("love", "hate", "antonym"),
    ("hot", "cold", "antonym"),
    ("birth", "death", "antonym"),
};

var meaningSteps = (MinGap: 0.15f, MaxSteps: 8);

foreach (var (from, to, kind) in pairs)
{
    Console.WriteLine($"── {from} → {to}   [{kind}]");
    Console.WriteLine($"   {Journey(new SpaceOptions(meaning, MinGap: meaningSteps.MinGap, MaxSteps: meaningSteps.MaxSteps), from, to)}");
}

Console.WriteLine();
Console.WriteLine("nearest-neighbor spot check (top 6):");
foreach (var probe in new[] { "night", "music", "king", "ocean" })
{
    Console.WriteLine($"  {probe,-8} {string.Join(", ", meaning.Propose(probe, 6))}");
}

// ── The register dial: Rarity's Value slides journeys between everyday and rare words ──
var wordlist = FindFile(Path.Combine("src", "Data", "processed", "rarity", "en.txt"));
if (wordlist is not null)
{
    Console.WriteLine();
    Console.WriteLine("register dial (semantic gradient + Rarity, weight 1):");
    var registers = new (string Label, WeightedAffinity[] Affinities)[]
    {
        ("rarity 0  ", new[] { new WeightedAffinity(Rarity.Load(new[] { new VL.Lib.IO.Path(wordlist) }, value: 0f), 1f) }),
        ("no rarity ", Array.Empty<WeightedAffinity>()),
        ("rarity 0.5", new[] { new WeightedAffinity(Rarity.Load(new[] { new VL.Lib.IO.Path(wordlist) }, value: 0.5f), 1f) }),
        ("rarity 1  ", new[] { new WeightedAffinity(Rarity.Load(new[] { new VL.Lib.IO.Path(wordlist) }, value: 1f), 1f) }),
    };
    var wideLine = new Gradient(Drift: 1.0f);

    foreach (var (from, to) in new[] { ("pencil", "ocean"), ("winter", "music"), ("king", "queen") })
    {
        Console.WriteLine($"  {from} → {to}");
        foreach (var (label, affinities) in registers)
        {
            var nav = new Navigator(new[] { new SpaceOptions(meaning, Mode: wideLine, MinGap: 0.15f, Affinities: affinities) });
            Console.WriteLine($"    {label}: {string.Join(" → ", nav.Travel(Route.Between(from, to)))}");
        }
    }
}

// ── Waypoint routing: extra anchors the journey must pass through (DESIGN §8) ──
Console.WriteLine();
Console.WriteLine("waypoints (semantic gradient, cat → dog):");
foreach (var via in new[] { Array.Empty<string>(), new[] { "night" }, new[] { "music", "ocean" } })
{
    var lerp = new TextLerp("cat", "dog",
        new Navigator(new[] { new SpaceOptions(meaning, MinGap: 0.15f, MaxSteps: 6) }), waypoints: via);
    var seen = new List<string>();
    for (int i = 0; i <= 400; i++)
    {
        var t = lerp.Sample(i / 400f).Text;
        if (seen.Count == 0 || seen[^1] != t) seen.Add(t);
    }
    Console.WriteLine($"  via [{string.Join(", ", via)}]: {string.Join(" → ", seen)}");
}

// ── Structure: blocks & lines pair at their own level; punctuation rides the word ──
Console.WriteLine();
Console.WriteLine("a small poem, two blocks → one block (semantic gradient):");
{
    var poemNav = new Navigator(new[] { new SpaceOptions(meaning, MinGap: 0.15f, MaxSteps: 6) });
    var lerp = new TextLerp(
        "the cat, the moon\nthe silent house\n\nwinter comes",
        "a dog barks!\nthe loud street",
        poemNav);
    foreach (var p in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
    {
        Console.WriteLine($"  [{p:F2}]");
        foreach (var line in lerp.Sample(p).Text.Split('\n'))
            Console.WriteLine($"        {(line.Length == 0 ? "·" : line)}");
    }
}

// ── Sound gradients: Phonetic has coordinates, so Gradient travels through SOUND ──
// English only: the processed en.txt (curated by PackBuilder like the packs).
// Drift lets the TRUE phonetic distance re-rank the on-line pool.
Console.WriteLine();
var enIpa = FindEnIpa();
if (enIpa is null)
{
    Console.WriteLine("phonetic: no processed en.txt found — skipping sound gradients");
}
else
{
    sw.Restart();
    var phonetic = Phonetic.Load(new[] { new VL.Lib.IO.Path(enIpa) });
    Console.WriteLine($"phonetic (en): {phonetic.Elements.Count:N0} words ({sw.Elapsed.TotalSeconds:F1}s to load)");

    // Sound walks by default — the sound MORPH: the alignment-based phonetic distance makes each step
    // a near-single-sound edit (night → nice → knife → … → love). A gradient through the coordinates
    // is a different aesthetic — sound-texture DRIFT along the line.
    var soundMorph = new Walk(PathsExplored: 16, Drift: 0.15f);
    var soundDrift = new Gradient(Drift: 0.5f);

    foreach (var (from, to) in new[]
    {
        ("night", "love"), ("cat", "dog"), ("fire", "water"),
        ("king", "queen"), ("whisper", "thunder"),
    })
    {
        sw.Restart();
        var morph = Journey(new SpaceOptions(phonetic, Mode: soundMorph, MinGap: 0.02f, MaxSteps: 16), from, to);
        var morphMs = sw.ElapsedMilliseconds;
        sw.Restart();
        var drift = Journey(new SpaceOptions(phonetic, Mode: soundDrift, MinGap: 0.05f, MaxSteps: 8), from, to);
        Console.WriteLine($"  {from} → {to}");
        Console.WriteLine($"    morph (Walk, {morphMs}ms):     {morph}");
        Console.WriteLine($"    drift (Gradient, {sw.ElapsedMilliseconds}ms): {drift}");
    }
}

static string? FindEnIpa() => FindFile(Path.Combine("src", "Data", "processed", "phonetic", "en.txt"));

static string? FindFile(string relative)
{
    var dir = AppContext.BaseDirectory;
    for (int i = 0; i < 10 && dir is not null; i++)
    {
        var candidate = Path.Combine(dir, relative);
        if (File.Exists(candidate)) return candidate;
        dir = Path.GetDirectoryName(dir);
    }
    return null;
}

static string Journey(SpaceOptions space, string from, string to)
{
    var coordinates = (ICoordinateSpace)space.Space;
    if (coordinates.CoordinatesOf(from).Count == 0 || coordinates.CoordinatesOf(to).Count == 0)
        return "(word has no coordinates)";
    var navigator = new Navigator(new[] { space });
    return string.Join(" → ", navigator.Travel(Route.Between(from, to)));
}

static string? FindPack()
{
    var dir = AppContext.BaseDirectory;
    for (int i = 0; i < 10 && dir is not null; i++)
    {
        var candidate = Path.Combine(dir, "src", "Data", "processed", "semantic", "en.sempack");
        if (File.Exists(candidate)) return candidate;
        dir = Path.GetDirectoryName(dir);
    }
    return null;
}
