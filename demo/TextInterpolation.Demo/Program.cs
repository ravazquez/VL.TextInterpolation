using VL.TextInterpolation;
using VL.TextInterpolation.Phonetics;

Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
Console.WriteLine("║           Text Interpolation Demo                            ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
Console.WriteLine();

// Show IPA database statistics
var transcriber = new IpaTranscriber();
Console.WriteLine($"═══ IPA Database Statistics ══════════════════════════════════════");
Console.WriteLine($"  Words in database: {transcriber.DatabaseCount:N0}");
Console.WriteLine();

// Test some lookups
Console.WriteLine("  Sample lookups (database vs rules):");
var testWords = new[] { ("fire", "en"), ("fuego", "es"), ("feu", "fr"), ("feuer", "de"), ("fogo", "pt") };
foreach (var (word, lang) in testWords)
{
    bool inDb = transcriber.HasExactTranscription(word);
    string ipa = transcriber.Transcribe(word, lang);
    string source = inDb ? "📚 DB" : "📝 Rules";
    Console.WriteLine($"    {word,-10} [{lang}]: /{ipa,-12}/ {source}");
}
Console.WriteLine();

// ═══════════════════════════════════════════════════════════════════════════
// PHONETIC GRAPH - ANY WORD TO ANY WORD
// ═══════════════════════════════════════════════════════════════════════════

Console.WriteLine("═══ PHONETIC GRAPH: ANY → ANY ════════════════════════════════════");
Console.WriteLine();

Console.WriteLine("Initializing phonetic graph...");
var sw = System.Diagnostics.Stopwatch.StartNew();
var graphWordCount = PhoneticGraphProvider.WordCount;
sw.Stop();
Console.WriteLine($"  Graph initialized: {graphWordCount:N0} words in {sw.ElapsedMilliseconds}ms");
Console.WriteLine();

void TestPhoneticPath(string source, string target)
{
    Console.WriteLine($"PATH: '{source}' → '{target}'");
    var pathSw = System.Diagnostics.Stopwatch.StartNew();
    var path = PhoneticGraphProvider.FindPath(source, target, maxSteps: 15);
    pathSw.Stop();
    
    if (path != null && path.Count > 0)
    {
        Console.WriteLine($"  Found path with {path.Count} steps in {pathSw.ElapsedMilliseconds}ms:");
        var analysis = PhoneticGraphProvider.Graph.AnalyzePath(path);
        foreach (var node in analysis)
        {
            string dist = node.DistanceToNext > 0 ? $" → {node.DistanceToNext:F2}" : "";
            Console.WriteLine($"    {node.Word,-15} [{node.Ipa,-15}]{dist}");
        }
    }
    else
    {
        Console.WriteLine($"  No path found ({pathSw.ElapsedMilliseconds}ms)");
    }
    Console.WriteLine();
}

// Test some interesting paths
TestPhoneticPath("casa", "mountain");
TestPhoneticPath("butterfly", "mariposa");
TestPhoneticPath("hello", "goodbye");
TestPhoneticPath("water", "agua");
TestPhoneticPath("aceptar", "cluster");  // User's test case

Console.WriteLine("═══════════════════════════════════════════════════════════════════");
Console.WriteLine();

string from = "hello";
string to = "world";

// Demo each core space
Console.WriteLine("═══ Character-Level Spaces ═══════════════════════════════════════");
Console.WriteLine();

var characterSpaces = new (string Name, ITextSpace Space)[]
{
    ("Ascii", TextSpaces.Ascii),
    ("Shuffle", TextSpaces.Shuffle),
    ("Alphabetic", TextSpaces.Alphabetic),
    ("Direct", TextSpaces.Direct),
    ("Typewriter", TextSpaces.Typewriter),
    ("Fade", TextSpaces.Fade),
    ("Wave", TextSpaces.Wave),
};

foreach (var (name, space) in characterSpaces)
{
    Console.WriteLine($"── {name} ──");
    float[] progressValues = { 0f, 0.25f, 0.5f, 0.75f, 1f };
    
    Console.Write("   ");
    foreach (float p in progressValues)
    {
        var result = TextLerp.Lerp(from, to, p, space);
        Console.Write($"[{p:F2}] \"{result.Text}\"  ");
    }
    Console.WriteLine();
    Console.WriteLine();
}

// Word-level spaces
Console.WriteLine("═══ Word-Level Spaces ════════════════════════════════════════════");
Console.WriteLine();

string fromPhrase = "hello world";
string toPhrase = "goodbye moon";

var wordSpaces = new (string Name, ITextSpace Space)[]
{
    ("Word (Default)", TextSpaces.Word),
    ("Word (Shuffle)", TextSpaces.WordShuffle),
};

foreach (var (name, space) in wordSpaces)
{
    Console.WriteLine($"── {name}: \"{fromPhrase}\" → \"{toPhrase}\" ──");
    float[] progressValues = { 0f, 0.3f, 0.5f, 0.7f, 1f };
    
    foreach (float p in progressValues)
    {
        var result = TextLerp.Lerp(fromPhrase, toPhrase, p, space);
        Console.WriteLine($"   [{p:F1}] \"{result.Text}\"");
    }
    Console.WriteLine();
}

// Combinators
Console.WriteLine("═══ Combinators ══════════════════════════════════════════════════");
Console.WriteLine();

Console.WriteLine("── Eased (Shuffle + EaseOutBounce) ──");
var easedSpace = TextSpaces.Eased(TextSpaces.Shuffle, EasingType.EaseOutBounce);
for (float p = 0f; p <= 1f; p += 0.2f)
{
    var result = TextLerp.Lerp(from, to, p, easedSpace);
    Console.WriteLine($"   [{p:F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("── PingPong (Fade) ──");
var pingPongSpace = TextSpaces.PingPong(TextSpaces.Fade);
for (float p = 0f; p <= 1f; p += 0.2f)
{
    var result = TextLerp.Lerp(from, to, p, pingPongSpace);
    Console.WriteLine($"   [{p:F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("── Stepped (Ascii, 5 steps) ──");
var steppedSpace = TextSpaces.Stepped(TextSpaces.Ascii, 5);
for (float p = 0f; p <= 1f; p += 0.15f)
{
    var result = TextLerp.Lerp(from, to, p, steppedSpace);
    Console.WriteLine($"   [{p:F2}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("── Sequence (Typewriter → Shuffle) ──");
var sequenceSpace = TextSpaces.Sequence(TextSpaces.Typewriter, TextSpaces.Shuffle);
for (float p = 0f; p <= 1f; p += 0.1f)
{
    var result = TextLerp.Lerp(from, to, p, sequenceSpace);
    Console.WriteLine($"   [{p:F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Poetry demo
Console.WriteLine("═══ Poetry Interpolation ═════════════════════════════════════════");
Console.WriteLine();

string stanza1 = "Shall I compare thee to a summer's day?";
string stanza2 = "Thou art more lovely and more temperate.";

Console.WriteLine($"From: \"{stanza1}\"");
Console.WriteLine($"To:   \"{stanza2}\"");
Console.WriteLine();

var poetrySpace = new WordSpace(
    InnerSpace: new ShuffleSpace(Seed: 42, SettleSpread: 0.6f, ShuffleDuration: 0.4f),
    WordOrder: SettleOrder.Random,
    Spread: 0.8f
);

for (float p = 0f; p <= 1f; p += 0.1f)
{
    var result = TextLerp.Lerp(stanza1, stanza2, p, poetrySpace);
    Console.WriteLine($"[{p:F1}] {result.Text}");
}
Console.WriteLine();

// Multilingual demo - Two-Layer Architecture
Console.WriteLine("═══ Multilingual: Two-Layer Architecture ═════════════════════════");
Console.WriteLine();

var multiSpace = TextSpaces.Multilingual;

// Test 1: Same cluster (amor → love)
Console.WriteLine("TEST 1: 'amor' → 'love' (SAME cluster - Love)");
Console.WriteLine("──────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("amor", "love", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 2: Different clusters but same frame (quiero → love)
Console.WriteLine("TEST 2: 'quiero' → 'love' (DIFF clusters, SAME AffectionExpression frame)");
Console.WriteLine("─────────────────────────────────────────────────────────────────────────");
Console.WriteLine($"  ShareFrame: {SemanticFrames.ShareFrame("quiero", "love")}");
Console.WriteLine($"  SameCluster: {CognateClusters.AreInSameCluster("quiero", "love")}");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("quiero", "love", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 3: Full phrase
Console.WriteLine("TEST 3: 'te quiero' → 'I love you' (full phrase)");
Console.WriteLine("────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("te quiero", "I love you", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 4: New vocabulary - Time expressions
Console.WriteLine("TEST 4: 'hoy' → 'today' (Time)");
Console.WriteLine("──────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("hoy", "today", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 5: Questions
Console.WriteLine("TEST 5: 'dónde' → 'where' (Question words)");
Console.WriteLine("───────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("dónde", "where", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 6: Adjectives
Console.WriteLine("TEST 6: 'grande' → 'big' (Size)");
Console.WriteLine("────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("grande", "big", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 7: Family
Console.WriteLine("TEST 7: 'madre' → 'mother' (Family)");
Console.WriteLine("────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("madre", "mother", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 8: Complex phrase with new vocabulary
Console.WriteLine("TEST 8: 'mi madre siempre dice' → 'my mother always says'");
Console.WriteLine("──────────────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("mi madre siempre dice", "my mother always says", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 9: Language filtering - ES only (no intermediate languages)
Console.WriteLine("TEST 9: Language filtering - 'amor' → 'love' with only ES+EN");
Console.WriteLine("──────────────────────────────────────────────────────────────");
var esEnSpace = MultilingualSpace.WithLanguages("es", "en");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("amor", "love", Math.Min(p, 1f), esEnSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 10: Romance-only path (no German)
Console.WriteLine("TEST 10: Romance-only path 'sol' → 'sun'");
Console.WriteLine("─────────────────────────────────────────");
var romanceSpace = MultilingualSpace.WithLanguages("es", "pt", "it", "fr", "en");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("sol", "sun", Math.Min(p, 1f), romanceSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 11: Complex phrase with different word counts
Console.WriteLine("TEST 11: 'mi corazón no volvió a ser el mismo' → 'my heart was never the same'");
Console.WriteLine("──────────────────────────────────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("mi corazón no volvió a ser el mismo", "my heart was never the same", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 12: Simpler phrase with matching structure
Console.WriteLine("TEST 12: 'mi corazón nunca fue el mismo' → 'my heart was never the same'");
Console.WriteLine("────────────────────────────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("mi corazón nunca fue el mismo", "my heart was never the same", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════╗");
Console.WriteLine("║                        Demo Complete                                                                                     ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════╝");

// UI Button Tests
Console.WriteLine("\n═══ UI BUTTON TESTS ═══════════════════════════════════════════\n");

Console.WriteLine("TEST: 'Aceptar' → 'Accept'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Aceptar", "Accept", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Cancelar' → 'Cancel'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Cancelar", "Cancel", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Guardar' → 'Save'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Guardar", "Save", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Buscar' → 'Search'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Buscar", "Search", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Descargar' → 'Download'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Descargar", "Download", Math.Min(p, 1f), multiSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}

// ═══════════════════════════════════════════════════════════════════════════
// PHONETIC MODE COMPARISON
// ═══════════════════════════════════════════════════════════════════════════

Console.WriteLine("\n═══ PHONETIC MODE - DEBUG DISTANCE MATRIX ══════════════════════\n");

var phoneticSpace = new MultilingualSpace(Mode: SimilarityMode.Phonetic);
var reorderer = PhoneticClusterReorderer.Instance;

// Show distance matrix for a cluster to understand why paths are the same
void ShowDistanceMatrix(string[] cluster, string name)
{
    Console.WriteLine($"Distance matrix for {name}: {string.Join(", ", cluster)}");
    Console.WriteLine();
    
    // Header
    Console.Write("              ");
    foreach (var w in cluster)
        Console.Write($"{w,-12}");
    Console.WriteLine();
    
    for (int i = 0; i < cluster.Length; i++)
    {
        var ipa1 = reorderer.GetIpa(cluster[i]);
        Console.Write($"{cluster[i],-12}  ");
        for (int j = 0; j < cluster.Length; j++)
        {
            if (i == j)
            {
                Console.Write($"{"---",-12}");
            }
            else
            {
                var ipa2 = reorderer.GetIpa(cluster[j]);
                var dist = PhoneticDistance.Calculate(ipa1, ipa2);
                Console.Write($"{dist,-12:F2}");
            }
        }
        Console.WriteLine($"  [{ipa1}]");
    }
    Console.WriteLine();
    
    // Calculate total distance for orthographic order
    float orthoTotal = 0;
    for (int i = 0; i < cluster.Length - 1; i++)
    {
        var ipa1 = reorderer.GetIpa(cluster[i]);
        var ipa2 = reorderer.GetIpa(cluster[i + 1]);
        orthoTotal += PhoneticDistance.Calculate(ipa1, ipa2);
    }
    Console.WriteLine($"Orthographic order total: {orthoTotal:F2}");
    
    // Try all permutations for small clusters to find optimal
    if (cluster.Length <= 6)
    {
        var best = FindBestPath(cluster);
        Console.WriteLine($"Best possible order:      {string.Join(" → ", best.path)}");
        Console.WriteLine($"Best total distance:      {best.distance:F2}");
        var improvement = orthoTotal > 0 ? (orthoTotal - best.distance) / orthoTotal * 100 : 0;
        Console.WriteLine($"Improvement possible:     {improvement:F1}%");
    }
    Console.WriteLine();
}

(string[] path, float distance) FindBestPath(string[] cluster)
{
    // For fair comparison, constrain to start with first word and end with last word
    // (same as the actual phonetic reordering does)
    var source = cluster[0];
    var target = cluster[^1];
    var middle = cluster[1..^1];
    
    if (middle.Length == 0)
        return (cluster, CalculatePathDist(cluster));
    
    var perms = GetPermutations(middle, middle.Length).ToList();
    float bestDist = float.MaxValue;
    string[]? bestPath = null;
    
    foreach (var perm in perms)
    {
        var permArr = new[] { source }.Concat(perm).Concat(new[] { target }).ToArray();
        float dist = CalculatePathDist(permArr);
        if (dist < bestDist)
        {
            bestDist = dist;
            bestPath = permArr;
        }
    }
    return (bestPath ?? cluster, bestDist);
}

float CalculatePathDist(string[] path)
{
    float total = 0;
    for (int i = 0; i < path.Length - 1; i++)
    {
        var ipa1 = reorderer.GetIpa(path[i]);
        var ipa2 = reorderer.GetIpa(path[i + 1]);
        total += PhoneticDistance.Calculate(ipa1, ipa2);
    }
    return total;
}

IEnumerable<IEnumerable<T>> GetPermutations<T>(IEnumerable<T> list, int length)
{
    if (length == 1) return list.Select(t => new T[] { t });
    return GetPermutations(list, length - 1)
        .SelectMany(t => list.Where(e => !t.Contains(e)),
            (t1, t2) => t1.Concat(new T[] { t2 }));
}

// Show actual cognate cluster paths (without German - that's why night/fire were same)
var nightCluster = new[] { "noche", "noite", "notte", "nuit", "night" };  // Actual cluster
ShowDistanceMatrix(nightCluster, "Night (actual cluster)");

// Show what would happen WITH German included
var nightWithGerman = new[] { "noche", "noite", "notte", "nuit", "nacht", "night" };
ShowDistanceMatrix(nightWithGerman, "Night (with German)");

// Heart cluster - this one showed 5.4% improvement
var heartCluster = new[] { "corazón", "coração", "cuore", "cœur", "heart" };
ShowDistanceMatrix(heartCluster, "Heart");

Console.WriteLine("═══ PHONETIC MODE - PATH COMPARISONS ═══════════════════════════\n");

void ShowPathComparison(string source, string target)
{
    Console.WriteLine($"'{source}' → '{target}'");
    
    var comparison = reorderer.CompareOrdering(source, target);
    
    Console.WriteLine($"  Orthographic path: {string.Join(" → ", comparison.OrthographicPath)}");
    Console.WriteLine($"  Phonetic path:     {string.Join(" → ", comparison.PhoneticPath)}");
    Console.WriteLine($"  Ortho phonetic dist: {comparison.OrthographicPhoneticDistance:F3}");
    Console.WriteLine($"  Phone phonetic dist: {comparison.PhoneticPhoneticDistance:F3}");
    Console.WriteLine($"  Improvement: {comparison.Improvement * 100:F1}%");
    Console.WriteLine();
    
    Console.WriteLine("  IPA transcriptions:");
    var analysis = reorderer.AnalyzePath(comparison.PhoneticPath);
    foreach (var step in analysis)
    {
        string distInfo = step.DistanceToNext > 0 ? $" (→ {step.DistanceToNext:F2})" : "";
        Console.WriteLine($"    {step.Word,-15} [{step.Ipa,-12}] {step.Language ?? "?"}{distInfo}");
    }
    Console.WriteLine();
}

ShowPathComparison("noche", "night");
ShowPathComparison("corazón", "heart");
ShowPathComparison("aceptar", "accept");
ShowPathComparison("amor", "love");
ShowPathComparison("fuego", "fire");

Console.WriteLine("\n═══ PHONETIC VS ORTHOGRAPHIC INTERPOLATION ═════════════════════\n");

void CompareInterpolation(string source, string target)
{
    Console.WriteLine($"'{source}' → '{target}'");
    Console.WriteLine("  Orthographic:");
    for (float p = 0f; p <= 1.01f; p += 0.25f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), multiSpace);
        Console.WriteLine($"    [{Math.Min(p, 1f):F2}] \"{result.Text}\"");
    }
    Console.WriteLine("  Phonetic:");
    for (float p = 0f; p <= 1.01f; p += 0.25f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), phoneticSpace);
        Console.WriteLine($"    [{Math.Min(p, 1f):F2}] \"{result.Text}\"");
    }
    Console.WriteLine();
}

CompareInterpolation("noche", "night");
CompareInterpolation("corazón", "heart");
CompareInterpolation("Aceptar", "Accept");

// Phrase tests
Console.WriteLine("\n═══ PHRASE TESTS - ORTHOGRAPHIC VS PHONETIC ════════════════════\n");

void ComparePhraseInterpolation(string source, string target)
{
    var orthoSpace = new MultilingualSpace(Mode: SimilarityMode.Orthographic);
    var phoneticSpace2 = new MultilingualSpace(Mode: SimilarityMode.Phonetic);
    
    Console.WriteLine($"'{source}' → '{target}'");
    Console.WriteLine("  Orthographic:");
    for (float p = 0f; p <= 1.01f; p += 0.1f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), orthoSpace);
        Console.WriteLine($"    [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
    }
    Console.WriteLine("  Phonetic:");
    for (float p = 0f; p <= 1.01f; p += 0.1f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), phoneticSpace2);
        Console.WriteLine($"    [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
    }
    Console.WriteLine();
}

ComparePhraseInterpolation("te amo", "i love you");
ComparePhraseInterpolation("buenos días", "good morning");
ComparePhraseInterpolation("mi casa es tu casa", "my house is your house");

// All three modes comparison
Console.WriteLine("\n═══ ALL MODES COMPARISON ═══════════════════════════════════════\n");

void CompareAllModes(string source, string target)
{
    var orthoSpace = new MultilingualSpace(Mode: SimilarityMode.Orthographic);
    var phoneticSpace3 = new MultilingualSpace(Mode: SimilarityMode.Phonetic);
    var semanticSpace = new MultilingualSpace(Mode: SimilarityMode.Semantic);
    
    Console.WriteLine($"'{source}' → '{target}'");
    
    Console.WriteLine("  ORTHOGRAPHIC (spelling similarity):");
    for (float p = 0f; p <= 1.01f; p += 0.2f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), orthoSpace);
        Console.WriteLine($"    [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
    }
    
    Console.WriteLine("  PHONETIC (sound similarity):");
    for (float p = 0f; p <= 1.01f; p += 0.2f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), phoneticSpace3);
        Console.WriteLine($"    [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
    }
    
    Console.WriteLine("  SEMANTIC (meaning/language family):");
    for (float p = 0f; p <= 1.01f; p += 0.2f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), semanticSpace);
        Console.WriteLine($"    [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
    }
    Console.WriteLine();
}

CompareAllModes("noche", "night");
CompareAllModes("amor", "love");
CompareAllModes("corazón", "heart");
CompareAllModes("fuego", "fire");

// Test the user's phrase
Console.WriteLine("\n═══ PHRASE TEST: 'to live or to die' → 'vivir o morir' ═════════\n");

void TestPhrase(string source, string target)
{
    var orthoSpace2 = new MultilingualSpace(Mode: SimilarityMode.Orthographic);
    var phoneticSpace4 = new MultilingualSpace(Mode: SimilarityMode.Phonetic);
    var semanticSpace2 = new MultilingualSpace(Mode: SimilarityMode.Semantic);
    
    Console.WriteLine($"'{source}' → '{target}'");
    
    Console.WriteLine("  ORTHOGRAPHIC:");
    for (float p = 0f; p <= 1.01f; p += 0.05f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), orthoSpace2);
        Console.WriteLine($"    [{Math.Min(p, 1f):F2}] \"{result.Text}\"");
    }
    
    Console.WriteLine("  PHONETIC:");
    for (float p = 0f; p <= 1.01f; p += 0.05f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), phoneticSpace4);
        Console.WriteLine($"    [{Math.Min(p, 1f):F2}] \"{result.Text}\"");
    }
    
    Console.WriteLine("  SEMANTIC:");
    for (float p = 0f; p <= 1.01f; p += 0.05f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), semanticSpace2);
        Console.WriteLine($"    [{Math.Min(p, 1f):F2}] \"{result.Text}\"");
    }
}

TestPhrase("to live or to die", "vivir o morir");
