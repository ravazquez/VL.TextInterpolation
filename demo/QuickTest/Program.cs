using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;

// Quick smoke test of the navigation model: morph "hello" -> "world" through the alphabet.
var morph = new TextLerp("hello", "world", new Navigator(new AlphabetSpace()));

for (int i = 0; i <= 8; i++)
{
    float progress = i / 8f;
    Console.WriteLine($"{progress:F2}: {morph.Sample(progress).Text}");
}
