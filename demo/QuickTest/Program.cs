using System.Diagnostics;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;

// A/B: raw pack vs all-but-the-top (Mu & Viswanath 2018) on real semantic journeys.
// Loads the local en-common pack, clones + centers it in memory, and prints Gradient
// journeys side by side for close pairs, distant pairs, and antonym traps.
// Falls back to the alphabet smoke test when no pack is present.

var packPath = FindPack();
if (packPath is null)
{
    Console.WriteLine("No en.sempack found — running the alphabet smoke test instead.");
    var lerp = new VL.TextInterpolation.TextLerp("hello", "world", new Navigator(new AlphabetSpace()));
    for (int i = 0; i <= 8; i++)
        Console.WriteLine($"{i / 8f:F2}: {lerp.Sample(i / 8f).Text}");
    return;
}

Console.WriteLine($"pack: {packPath}");
var sw = Stopwatch.StartNew();
var raw = SemanticPack.Load(packPath);
Console.WriteLine($"loaded {raw.Vectors.Count:N0} words in {sw.Elapsed.TotalSeconds:F1}s");

// Clone the store, center the clone, index it.
sw.Restart();
var rowView = new SemanticSpace(raw.Vectors, buildIndex: false); // coordinate view over the raw rows
var centeredVectors = new WordVectors();
for (int i = 0; i < raw.Vectors.Words.Count; i++)
{
    string word = raw.Vectors.Words[i];
    centeredVectors.Add(word, raw.Vectors.LanguagesOf(word).FirstOrDefault(string.Empty), (float[])rowView.CoordinateAt(i).Clone());
}
EmbeddingPostProcess.AllButTheTop(centeredVectors, components: 3);
var centeredIndex = new IvfIndex(centeredVectors);
Console.WriteLine($"cloned + centered (3 components) + indexed in {sw.Elapsed.TotalSeconds:F1}s");
Console.WriteLine();

var spaceRaw = new SemanticSpace(raw.Vectors, raw.Index);
var spaceCentered = new SemanticSpace(centeredVectors, centeredIndex);

// Isotropy diagnostic: mean cosine of random pairs (near 0 = spread out, near 1 = cone).
Console.WriteLine($"mean random-pair cosine   raw: {MeanCos(raw.Vectors):F3}   centered: {MeanCos(centeredVectors):F3}");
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

var options = new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 8, Drift: 0.1f);

foreach (var (from, to, kind) in pairs)
{
    Console.WriteLine($"── {from} → {to}   [{kind}]");
    Console.WriteLine($"   raw:      {Journey(spaceRaw, from, to, options)}");
    Console.WriteLine($"   centered: {Journey(spaceCentered, from, to, options)}");
}

Console.WriteLine();
Console.WriteLine("nearest-neighbour spot check (top 6):");
foreach (var probe in new[] { "night", "music", "king", "ocean" })
{
    Console.WriteLine($"  {probe,-8} raw:      {string.Join(", ", spaceRaw.Propose(probe, 6))}");
    Console.WriteLine($"  {probe,-8} centered: {string.Join(", ", spaceCentered.Propose(probe, 6))}");
}

// ── The register dial: FrequencyAffinity slides journeys between plain and arcane ──
var wordlist = FindFile(Path.Combine("src", "Data", "sources", "wordlists", "en_50k.txt"));
if (wordlist is not null)
{
    Console.WriteLine();
    Console.WriteLine("register dial (semantic gradient + FrequencyAffinity, weight 1):");
    var registers = new (string Label, WeightedAffinity[] Affinities)[]
    {
        ("plain ", new[] { new WeightedAffinity(FrequencyAffinity.Load(wordlist), 1f) }),
        ("neutral", Array.Empty<WeightedAffinity>()),
        ("arcane", new[] { new WeightedAffinity(FrequencyAffinity.Load(wordlist, preferRare: true), 1f) }),
    };
    var registerOptions = new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f, Drift: 1.0f);

    foreach (var (from, to) in new[] { ("pencil", "ocean"), ("winter", "music"), ("king", "queen") })
    {
        Console.WriteLine($"  {from} → {to}");
        foreach (var (label, affinities) in registers)
        {
            var nav = new Navigator(new[] { new WeightedSpace(spaceRaw, 1f) }, affinities, registerOptions);
            Console.WriteLine($"    {label}: {string.Join(" → ", nav.Travel(Route.Between(from, to)))}");
        }
    }
}

// ── Waypoint routing: extra anchors the journey must pass through (DESIGN §8) ──
Console.WriteLine();
Console.WriteLine("waypoints (semantic gradient, cat → dog):");
var wpOptions = new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 6);
foreach (var via in new[] { Array.Empty<string>(), new[] { "night" }, new[] { "music", "ocean" } })
{
    var lerp = new VL.TextInterpolation.TextLerp("cat", "dog",
        new Navigator(spaceRaw, wpOptions), waypoints: via);
    var seen = new List<string>();
    for (int i = 0; i <= 400; i++)
    {
        var t = lerp.Sample(i / 400f).Text;
        if (seen.Count == 0 || seen[^1] != t) seen.Add(t);
    }
    Console.WriteLine($"  via [{string.Join(", ", via)}]: {string.Join(" → ", seen)}");
}

// ── Structure: blocks & lines align at their own level; punctuation rides the word ──
Console.WriteLine();
Console.WriteLine("a small poem, two blocks → one block (semantic gradient):");
{
    var poemNav = new Navigator(spaceRaw, new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 6));
    var lerp = new VL.TextInterpolation.TextLerp(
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

// ── Sound gradients: PhoneticSpace is now charted, so Gradient travels through SOUND ──
// English-only chart (all six languages at once muddies the sound line), via the new
// per-directory Load. Drift lets the TRUE phonetic distance re-rank the on-line pool.
Console.WriteLine();
var enIpa = FindEnIpa();
if (enIpa is null)
{
    Console.WriteLine("phonetic: no en_US.txt IPA data found — skipping sound gradients");
}
else
{
    sw.Restart();
    var scratch = Path.Combine(Path.GetTempPath(), "vl-textinterp-ipa-en");
    Directory.CreateDirectory(scratch);
    File.Copy(enIpa, Path.Combine(scratch, "en.txt"), overwrite: true);
    // The curation seam: restrict the sound chart to the semantic pack's curated vocabulary
    // (frequency-cut, lemma-filtered, blocklisted) instead of raw ipa-dict names/fragments.
    var phonetic = PhoneticSpace.Load(new VL.Lib.IO.Path(scratch), raw.Vectors.Words);
    Console.WriteLine($"phonetic chart (en, curated): {phonetic.Elements.Count:N0} words ({sw.Elapsed.TotalSeconds:F1}s to load)");

    // Walk is the sound-MORPH tool: the alignment-based phonetic distance makes each step a
    // near-single-sound edit (night → nice → knife → … → love). Gradient over the chart is a
    // different aesthetic — sound-texture DRIFT along the line.
    var soundMorph = new NavigatorOptions(Mode: TravelMode.Walk,
        BeamWidth: 16, Stride: 3f, MinStep: 0.02f, ProposalsPerStep: 32, StepBudget: 16, Drift: 0.15f);
    var soundDrift = new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 8, MinStep: 0.05f, Drift: 0.5f);

    foreach (var (from, to) in new[]
    {
        ("night", "love"), ("cat", "dog"), ("fire", "water"),
        ("king", "queen"), ("whisper", "thunder"),
    })
    {
        sw.Restart();
        var morph = Journey(phonetic, from, to, soundMorph);
        var morphMs = sw.ElapsedMilliseconds;
        sw.Restart();
        var drift = Journey(phonetic, from, to, soundDrift);
        Console.WriteLine($"  {from} → {to}");
        Console.WriteLine($"    morph (Walk, {morphMs}ms):     {morph}");
        Console.WriteLine($"    drift (Gradient, {sw.ElapsedMilliseconds}ms): {drift}");
    }
}

static string? FindEnIpa() => FindFile(Path.Combine("src", "Data", "processed", "ipa-dict", "en.txt"));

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

static string Journey(ICoordinateSpace space, string from, string to, NavigatorOptions options)
{
    if (space.CoordinatesOf(from).Count == 0 || space.CoordinatesOf(to).Count == 0)
        return "(word not charted)";
    var navigator = new Navigator(space, options);
    return string.Join(" → ", navigator.Travel(Route.Between(from, to)));
}

static float MeanCos(WordVectors store)
{
    var rng = new Random(42);
    float sum = 0;
    const int Pairs = 2000;
    for (int t = 0; t < Pairs; t++)
    {
        int a = rng.Next(store.Count), b = rng.Next(store.Count);
        if (a == b) { t--; continue; }
        sum += 1f - 2f * store.Distance(store.Words[a], store.Words[b]);
    }
    return sum / Pairs;
}

static string? FindPack()
{
    var dir = AppContext.BaseDirectory;
    for (int i = 0; i < 10 && dir is not null; i++)
    {
        var candidate = Path.Combine(dir, "src", "Data", "processed", "numberbatch", "en.sempack");
        if (File.Exists(candidate)) return candidate;
        dir = Path.GetDirectoryName(dir);
    }
    return null;
}
