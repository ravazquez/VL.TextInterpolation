using VL.TextInterpolation;
using VL.TextInterpolation.Orthographic;
using VL.TextInterpolation.Phonetics;
using System.Diagnostics;

Console.WriteLine("Testing performance...");

// Set explicit data path
var dataPath = @"C:\Users\ravaz\Documents\Trabajo\vvvv\string-interpolation\src\Data\ipa-dict";
Console.WriteLine($"Data path: {dataPath}");

var sw = Stopwatch.StartNew();
PhoneticGraphProvider.SetDataPathAndReinitialize(dataPath);
sw.Stop();
Console.WriteLine($"Phonetic loaded in {sw.ElapsedMilliseconds}ms, {PhoneticGraphProvider.WordCount} words");

// Now orthographic
sw.Restart();
OrthographicGraphProvider.Reinitialize();
sw.Stop();
Console.WriteLine($"Orthographic loaded in {sw.ElapsedMilliseconds}ms, {OrthographicGraphProvider.WordCount} words");

// Test orthographic paths
Console.WriteLine("\nOrthographic paths:");
var pairs = new[] {
    ("noche", "night"),
    ("amor", "love"),
    ("descubrí", "decía"),
};

foreach (var (from, to) in pairs)
{
    sw.Restart();
    var path = OrthographicGraphProvider.FindPath(from, to);
    sw.Stop();
    Console.WriteLine($"  {from} -> {to}: {sw.ElapsedMilliseconds}ms, {path?.Count ?? 0} steps");
}

// Test full interpolation
Console.WriteLine("\n=== FULL INTERPOLATION TEST ===");

string fromText = @"descubrí entonces
que aquel crucifijo
guindando entre siliconas
era una excelente síntesis
de la moral moderna";

string toText = @"decía mi amigo
que el amor era un trampa
impuesta sobre el hombre
por la biología
para garantizar
la perpetuación de la especie.";

Console.WriteLine($"FROM ({fromText.Length} chars):\n{fromText}\n");
Console.WriteLine($"TO ({toText.Length} chars):\n{toText}\n");

// Test ORTHOGRAPHIC mode
Console.WriteLine("--- ORTHOGRAPHIC MODE ---");
var ortho = new MultilingualSpace(Mode: SimilarityMode.Orthographic);
for (float p = 0f; p <= 1.01f; p += 0.25f)
{
    sw.Restart();
    var result = TextLerp.Lerp(fromText, toText, Math.Min(p, 1f), ortho);
    sw.Stop();
    Console.WriteLine($"[{Math.Min(p, 1f):F2}] {sw.ElapsedMilliseconds}ms: {result.Text.Replace("\n", " / ")}");
}

// Test PHONETIC mode
Console.WriteLine("\n--- PHONETIC MODE ---");
var phonetic = new MultilingualSpace(Mode: SimilarityMode.Phonetic);
for (float p = 0f; p <= 1.01f; p += 0.25f)
{
    sw.Restart();
    var result = TextLerp.Lerp(fromText, toText, Math.Min(p, 1f), phonetic);
    sw.Stop();
    Console.WriteLine($"[{Math.Min(p, 1f):F2}] {sw.ElapsedMilliseconds}ms: {result.Text.Replace("\n", " / ")}");
}

// RUN AGAIN TO TEST CACHING
Console.WriteLine("\n=== SECOND RUN (CACHED) ===");

Console.WriteLine("\n--- ORTHOGRAPHIC MODE (2nd) ---");
for (float p = 0f; p <= 1.01f; p += 0.25f)
{
    sw.Restart();
    var result = TextLerp.Lerp(fromText, toText, Math.Min(p, 1f), ortho);
    sw.Stop();
    Console.WriteLine($"[{Math.Min(p, 1f):F2}] {sw.ElapsedMilliseconds}ms");
}

Console.WriteLine("\n--- PHONETIC MODE (2nd) ---");
for (float p = 0f; p <= 1.01f; p += 0.25f)
{
    sw.Restart();
    var result = TextLerp.Lerp(fromText, toText, Math.Min(p, 1f), phonetic);
    sw.Stop();
    Console.WriteLine($"[{Math.Min(p, 1f):F2}] {sw.ElapsedMilliseconds}ms");
}

Console.WriteLine("\nDone!");
