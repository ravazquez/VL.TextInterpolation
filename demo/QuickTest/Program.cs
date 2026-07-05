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
    Console.WriteLine("No en-common.sempack found — running the alphabet smoke test instead.");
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
    centeredVectors.Add(word, raw.Vectors.LanguageOf(word), (float[])rowView.CoordinateAt(i).Clone());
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

static string Journey(SemanticSpace space, string from, string to, NavigatorOptions options)
{
    if (space.CoordinateOf(from) is null || space.CoordinateOf(to) is null)
        return "(word not in pack)";
    var navigator = new Navigator(space, options);
    var path = navigator.Travel(Route.Between(from, to));
    return string.Join(" → ", path);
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
        var candidate = Path.Combine(dir, "src", "Data", "numberbatch", "en-common.sempack");
        if (File.Exists(candidate)) return candidate;
        dir = Path.GetDirectoryName(dir);
    }
    return null;
}
