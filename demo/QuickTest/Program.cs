using VL.TextInterpolation.Phonetics;
using System.Diagnostics;

// Pre-warm
Console.WriteLine($"Pre-loading graph... Status: {PhoneticGraphProvider.Status}");
var wc = PhoneticGraphProvider.WordCount;
Console.WriteLine($"Graph has {wc} words. Status: {PhoneticGraphProvider.Status}");

// Now test paths
var pairs = new[] {
    ("descubrí", "decía"),
    ("entonces", "mi"),
    ("que", "amigo"),
    ("aquel", "que"),
    ("crucifijo", "el"),
};

Console.WriteLine("\nPath times:");
foreach (var (from, to) in pairs)
{
    var sw = Stopwatch.StartNew();
    var path = PhoneticGraphProvider.FindPath(from, to, maxSteps: 12);
    sw.Stop();
    Console.WriteLine($"  {from} -> {to}: {sw.ElapsedMilliseconds}ms (path: {(path != null ? path.Count : 0)} steps)");
}
