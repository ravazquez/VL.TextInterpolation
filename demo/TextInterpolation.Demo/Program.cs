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
        var graph = PhoneticGraphProvider.Graph;
        if (graph != null)
        {
            var analysis = graph.AnalyzePath(path);
            foreach (var node in analysis)
            {
                string dist = node.DistanceToNext > 0 ? $" → {node.DistanceToNext:F2}" : "";
                Console.WriteLine($"    {node.Word,-15} [{node.Ipa,-15}]{dist}");
            }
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

// Phonetic Space demo - IPA-based pathfinding
Console.WriteLine("═══ Phonetic Space: IPA-based Pathfinding ════════════════════════");
Console.WriteLine();

var phoneticSpace = TextSpaces.Phonetic;

// Test 1: amor → love (phonetic path)
Console.WriteLine("TEST 1: 'amor' → 'love' (phonetic path)");
Console.WriteLine("──────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("amor", "love", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 2: quiero → love (phonetic path)
Console.WriteLine("TEST 2: 'quiero' → 'love' (phonetic path through IPA graph)");
Console.WriteLine("─────────────────────────────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("quiero", "love", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 3: Full phrase
Console.WriteLine("TEST 3: 'te quiero' → 'I love you' (full phrase)");
Console.WriteLine("────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("te quiero", "I love you", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 4: Time expressions
Console.WriteLine("TEST 4: 'hoy' → 'today' (Time)");
Console.WriteLine("──────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("hoy", "today", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 5: Questions
Console.WriteLine("TEST 5: 'dónde' → 'where' (Question words)");
Console.WriteLine("───────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("dónde", "where", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 6: Adjectives
Console.WriteLine("TEST 6: 'grande' → 'big' (Size)");
Console.WriteLine("────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("grande", "big", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 7: Family
Console.WriteLine("TEST 7: 'madre' → 'mother' (Family)");
Console.WriteLine("────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("madre", "mother", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 8: Complex phrase
Console.WriteLine("TEST 8: 'mi madre siempre dice' → 'my mother always says'");
Console.WriteLine("──────────────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("mi madre siempre dice", "my mother always says", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 9: Language filtering - ES only
Console.WriteLine("TEST 9: Language filtering - 'amor' → 'love' with only ES+EN");
Console.WriteLine("──────────────────────────────────────────────────────────────");
var esEnSpace = PhoneticSpace.WithLanguages("es", "en");
for (float p = 0f; p <= 1.01f; p += 0.2f)
{
    var result = TextLerp.Lerp("amor", "love", Math.Min(p, 1f), esEnSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 10: Romance-only path
Console.WriteLine("TEST 10: Romance-only path 'sol' → 'sun'");
Console.WriteLine("─────────────────────────────────────────");
var romanceSpace = PhoneticSpace.WithLanguages("es", "pt", "it", "fr", "en");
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
    var result = TextLerp.Lerp("mi corazón no volvió a ser el mismo", "my heart was never the same", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

// Test 12: Simpler phrase with matching structure
Console.WriteLine("TEST 12: 'mi corazón nunca fue el mismo' → 'my heart was never the same'");
Console.WriteLine("────────────────────────────────────────────────────────────────────────");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("mi corazón nunca fue el mismo", "my heart was never the same", Math.Min(p, 1f), phoneticSpace);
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
    var result = TextLerp.Lerp("Aceptar", "Accept", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Cancelar' → 'Cancel'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Cancelar", "Cancel", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Guardar' → 'Save'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Guardar", "Save", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Buscar' → 'Search'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Buscar", "Search", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}
Console.WriteLine();

Console.WriteLine("TEST: 'Descargar' → 'Download'");
for (float p = 0f; p <= 1.01f; p += 0.1f)
{
    var result = TextLerp.Lerp("Descargar", "Download", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"  [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
}

// ═══════════════════════════════════════════════════════════════════════════
// PHONETIC PATH ANALYSIS
// ═══════════════════════════════════════════════════════════════════════════

Console.WriteLine("\n═══ PHONETIC PATH ANALYSIS ══════════════════════════════════════\n");

void AnalyzePhoneticPath(string source, string target)
{
    Console.WriteLine($"PATH: '{source}' → '{target}'");
    var path = PhoneticGraphProvider.FindPath(source, target, maxSteps: 15);
    
    if (path != null && path.Count > 0)
    {
        Console.WriteLine($"  Found path with {path.Count} steps:");
        var graph = PhoneticGraphProvider.Graph;
        if (graph != null)
        {
            var analysis = graph.AnalyzePath(path);
            foreach (var node in analysis)
            {
                string dist = node.DistanceToNext > 0 ? $" → {node.DistanceToNext:F2}" : "";
                Console.WriteLine($"    {node.Word,-15} [{node.Ipa,-15}]{dist}");
            }
        }
    }
    else
    {
        Console.WriteLine("  No path found");
    }
    Console.WriteLine();
}

AnalyzePhoneticPath("noche", "night");
AnalyzePhoneticPath("corazón", "heart");
AnalyzePhoneticPath("aceptar", "accept");
AnalyzePhoneticPath("amor", "love");
AnalyzePhoneticPath("fuego", "fire");

Console.WriteLine("\n═══ PHRASE TESTS ════════════════════════════════════════════════\n");

void TestPhraseInterpolation(string source, string target)
{
    Console.WriteLine($"'{source}' → '{target}'");
    Console.WriteLine("  Phonetic Space:");
    for (float p = 0f; p <= 1.01f; p += 0.1f)
    {
        var result = TextLerp.Lerp(source, target, Math.Min(p, 1f), phoneticSpace);
        Console.WriteLine($"    [{Math.Min(p, 1f):F1}] \"{result.Text}\"");
    }
    Console.WriteLine();
}

TestPhraseInterpolation("te amo", "i love you");
TestPhraseInterpolation("buenos días", "good morning");
TestPhraseInterpolation("mi casa es tu casa", "my house is your house");

// Final phrase test
Console.WriteLine("\n═══ PHRASE TEST: 'to live or to die' → 'vivir o morir' ═════════\n");

Console.WriteLine("'to live or to die' → 'vivir o morir'");
Console.WriteLine("  PHONETIC:");
for (float p = 0f; p <= 1.01f; p += 0.05f)
{
    var result = TextLerp.Lerp("to live or to die", "vivir o morir", Math.Min(p, 1f), phoneticSpace);
    Console.WriteLine($"    [{Math.Min(p, 1f):F2}] \"{result.Text}\"");
}
