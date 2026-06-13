using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;

Console.WriteLine("VL.TextInterpolation — navigation model demo");
Console.WriteLine();

// Character space: walk each letter through the alphabet.
Show("Alphabet (character space)  cat → dog",
    new Morph("cat", "dog", new Navigator(new AlphabetSpace())));

// Word space: morph through real words by spelling (an orthographic ladder).
string[] vocab =
{
    "cat", "cot", "cog", "dog", "the", "big", "dig", "bog",
    "bat", "bad", "dad", "cap", "car", "bog", "hot", "hog",
};
Show("Orthographic (word space)  the cat → the dog",
    new Morph("the cat", "the dog", new Navigator(new OrthographicSpace(vocab))));

// Deep mix: spelling and sound voting together on each step.
var mix = new Navigator(new (ISpace, float)[]
{
    (new OrthographicSpace(vocab), 0.6f),
    (new PhoneticSpace(), 0.4f),
});
Show("Deep mix (spelling + sound)  the cat → the dog",
    new Morph("the cat", "the dog", mix));

static void Show(string title, Morph morph)
{
    Console.WriteLine(title);
    for (int i = 0; i <= 5; i++)
    {
        float progress = i / 5f;
        Console.WriteLine($"  [{progress:F1}] {morph.Sample(progress).Text}");
    }
    Console.WriteLine();
}
