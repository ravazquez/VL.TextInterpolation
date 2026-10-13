using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;

Console.WriteLine("VL.TextInterpolation — navigation model demo");
Console.WriteLine();

// Data locations are always explicit (run from the repo root; see docs/DATA.md).
var enPack = Path.Combine("src", "Data", "processed", "numberbatch", "en.sempack");
var ipaDir = Path.Combine("src", "Data", "processed", "ipa-dict");

// Character space: walk each letter through the alphabet.
Show("Alphabet (character space)  cat → dog",
    new TextLerp("cat", "dog", new Navigator(new AlphabetSpace())));

// Word space: lerp through real words by spelling (an orthographic ladder).
string[] vocab =
{
    "cat", "cot", "cog", "dog", "the", "big", "dig", "bog",
    "bat", "bad", "dad", "cap", "car", "bog", "hot", "hog",
};
Show("Orthographic (word space)  the cat → the dog",
    new TextLerp("the cat", "the dog", new Navigator(new OrthographicSpace(vocab))));

// Deep mix: spelling and sound voting together on each step (needs the English IPA file).
if (File.Exists(Path.Combine(ipaDir, "en.txt")))
{
    var sound = PhoneticSpace.Load(new VL.Lib.IO.Path(ipaDir), files: new[] { "en.txt" });
    var mix = new Navigator(
        new ISpace[] { new OrthographicSpace(vocab), sound },
        new[] { 0.6f, 0.4f });
    Show("Deep mix (spelling + sound)  the cat → the dog",
        new TextLerp("the cat", "the dog", mix));
}
else
{
    Console.WriteLine($"Deep mix (spelling + sound) — needs {Path.Combine(ipaDir, "en.txt")} (see docs/DATA.md)");
    Console.WriteLine();
}

// Semantic (meaning) — only when the English pack is present (see docs/DATA.md).
if (File.Exists(enPack))
{
    var semantic = SemanticSpace.Load(new[] { new VL.Lib.IO.Path(enPack) });
    var vectors = semantic.Vectors;
    Console.WriteLine($"Semantic (word space) — nearest by meaning   [{vectors.Count} words]");
    foreach (var word in new[] { "love", "cat", "water", "night" })
        Console.WriteLine($"  {word,-6} → {string.Join(", ", semantic.Propose(word, 6))}");
}
else
{
    Console.WriteLine("Semantic (word space) — drop ConceptNet Numberbatch data in src/Data/processed/numberbatch/ (see docs/DATA.md)");
}
Console.WriteLine();

static void Show(string title, TextLerp lerp)
{
    Console.WriteLine(title);
    for (int i = 0; i <= 5; i++)
    {
        float progress = i / 5f;
        Console.WriteLine($"  [{progress:F1}] {lerp.Sample(progress).Text}");
    }
    Console.WriteLine();
}
