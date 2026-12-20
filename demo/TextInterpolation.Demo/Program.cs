using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using VL.TextInterpolation;

Console.WriteLine("VL.TextInterpolation: navigation model demo");
Console.WriteLine();

// The packs: the repository's own when run from its root folder, or the ones the PackBuilder node
// built in its default folder (docs/DATA.md).
var packs = Path.Combine("src", "Data", "processed");
if (!Directory.Exists(packs))
    packs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VL.TextInterpolation", "packs");
var enPack = Path.Combine(packs, "semantic", "en.sempack");
var enIpa = Path.Combine(packs, "phonetic", "en.txt");

// Character space: walk each letter through the alphabet.
Show("Alphabet (character space)  cat → dog",
    new TextLerp("cat", "dog", new Navigator(Ordinal.Alphabet("en"))));

// Word space: lerp through real words by spelling (an orthographic ladder).
string[] vocab =
{
    "cat", "cot", "cog", "dog", "the", "big", "dig", "bog",
    "bat", "bad", "dad", "cap", "car", "bog", "hot", "hog",
};
Show("Orthographic (word space)  the cat → the dog",
    new TextLerp("the cat", "the dog", new Navigator(new Orthographic(vocab))));

// Deep mix: spelling and sound voting together on each step (needs the English phonetic pack).
if (File.Exists(enIpa))
{
    var sound = Phonetic.Load(new[] { new VL.Lib.IO.Path(enIpa) });
    var mix = new Navigator(new[] { new SpaceOptions(new Orthographic(vocab), 0.6f), new SpaceOptions(sound, 0.4f) });
    Show("Deep mix (spelling + sound)  the cat → the dog",
        new TextLerp("the cat", "the dog", mix));
}
else
{
    Console.WriteLine($"Deep mix (spelling + sound): needs {enIpa} (see docs/DATA.md)");
    Console.WriteLine();
}

// Semantic (meaning): only when the English pack is present (see docs/DATA.md).
if (File.Exists(enPack))
{
    var semantic = Semantic.Load(new[] { new VL.Lib.IO.Path(enPack) });
    Console.WriteLine($"Semantic (word space): nearest by meaning   [{semantic.Elements.Count} words]");
    foreach (var word in new[] { "love", "cat", "water", "night" })
        Console.WriteLine($"  {word,-6} → {string.Join(", ", semantic.Propose(word, 6))}");
}
else
{
    Console.WriteLine($"Semantic (word space): needs {enPack} (see docs/DATA.md)");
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
