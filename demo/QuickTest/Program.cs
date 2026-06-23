using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;

// Quick smoke test of the navigation model: lerp "hello" -> "world" through the alphabet.
var lerp = new TextLerp("hello", "world", new Navigator(new AlphabetSpace()));

for (int i = 0; i <= 8; i++)
{
    float progress = i / 8f;
    Console.WriteLine($"{progress:F2}: {lerp.Sample(progress).Text}");
}
