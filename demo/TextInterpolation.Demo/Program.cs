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
