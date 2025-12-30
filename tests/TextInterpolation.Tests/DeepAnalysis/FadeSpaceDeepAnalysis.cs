using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of FadeSpace behavior.
/// 
/// FadeSpace creates a "wipe" or "dissolve" effect where characters
/// transition from source to target as a wave sweeps across the text.
/// Think of it like a reveal wipe in video editing.
/// </summary>
public class FadeSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public FadeSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_WaveSweep()
    {
        _output.WriteLine("=== FadeSpace: Wave Sweep Effect ===\n");
        _output.WriteLine("A wave sweeps across, changing characters from source to target.\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.3f);

        _output.WriteLine("\"AAAAA\" → \"ZZZZZ\" (left to right):\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("AAAAA", "ZZZZZ", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Wave moves left→right, each char flips A→Z");
    }

    [Fact]
    public void Feature_AllDirections()
    {
        _output.WriteLine("=== All Fade Directions ===\n");

        var directions = new[]
        {
            (FadeDirection.LeftToRight, "Left → Right"),
            (FadeDirection.RightToLeft, "Right → Left"),
            (FadeDirection.Center, "Center → Edges"),
            (FadeDirection.Edges, "Edges → Center")
        };

        foreach (var (dir, name) in directions)
        {
            var space = new FadeSpace(Direction: dir, Softness: 0.2f);

            _output.WriteLine($"{name}:");
            for (float p = 0f; p <= 1f; p += 0.25f)
            {
                var result = space.Interpolate("ABCDE", "12345", p);
                _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Feature_Softness_Hard()
    {
        _output.WriteLine("=== Softness = 0 (Hard Edge) ===\n");
        _output.WriteLine("Sharp boundary between source and target:\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.01f);

        _output.WriteLine("\"SOURCE\" → \"TARGET\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("SOURCE", "TARGET", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Clean, sharp wipe - no gradient");
    }

    [Fact]
    public void Feature_Softness_Soft()
    {
        _output.WriteLine("=== Softness = 1 (Very Soft Edge) ===\n");
        _output.WriteLine("Gradual blend across many characters:\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 1.0f);

        _output.WriteLine("\"SOURCE\" → \"TARGET\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("SOURCE", "TARGET", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Characters change more gradually across the text");
    }

    [Fact]
    public void Feature_SoftnessComparison()
    {
        _output.WriteLine("=== Softness Comparison ===\n");
        _output.WriteLine("Different softness values at progress=0.5:\n");

        var softnessValues = new[] { 0.0f, 0.2f, 0.5f, 0.8f, 1.0f };

        _output.WriteLine("  Softness | Result");
        _output.WriteLine("  -------- | ------");

        foreach (var softness in softnessValues)
        {
            var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: softness);
            var result = space.Interpolate("AAAAAAAAAA", "ZZZZZZZZZZ", 0.5f);
            _output.WriteLine($"  {softness:F1}      | \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Lower softness = sharper transition boundary");
    }

    [Fact]
    public void VisualEffect_TextReveal()
    {
        _output.WriteLine("=== Visual Effect: Text Reveal ===\n");
        _output.WriteLine("Revealing hidden text with a sweep:\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.4f);

        string hidden = "##########";
        string revealed = "SECRET MSG";

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(hidden, revealed, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void VisualEffect_CenterReveal()
    {
        _output.WriteLine("=== Visual Effect: Center Reveal ===\n");
        _output.WriteLine("Text revealed from center outward:\n");

        var space = new FadeSpace(Direction: FadeDirection.Center, Softness: 0.3f);

        string hidden = "***********";
        string revealed = "HELLO WORLD";

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(hidden, revealed, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Center changes first, edges last");
    }

    [Fact]
    public void VisualEffect_EdgeReveal()
    {
        _output.WriteLine("=== Visual Effect: Edge-Inward Reveal ===\n");
        _output.WriteLine("Text revealed from edges toward center:\n");

        var space = new FadeSpace(Direction: FadeDirection.Edges, Softness: 0.3f);

        string hidden = "***********";
        string revealed = "HELLO WORLD";

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(hidden, revealed, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Edges change first, center last");
    }

    [Fact]
    public void Comparison_FadeVsDirect()
    {
        _output.WriteLine("=== FadeSpace vs DirectSpace ===\n");

        var fade = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.3f);
        var direct = new DirectSpace();

        _output.WriteLine("Both transition \"AAA\" → \"ZZZ\":\n");
        _output.WriteLine("  Prog   Fade    Direct");
        _output.WriteLine("  ----   ----    ------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var fadeResult = fade.Interpolate("AAA", "ZZZ", p);
            var directResult = direct.Interpolate("AAA", "ZZZ", p);

            _output.WriteLine($"  {p:F1}    \"{fadeResult.Text}\"   \"{directResult.Text}\"");
        }

        _output.WriteLine("\n✓ Fade: gradual sweep | Direct: instant swap");
    }

    [Fact]
    public void Comparison_FadeVsShuffle()
    {
        _output.WriteLine("=== FadeSpace vs ShuffleSpace ===\n");

        var fade = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.3f);
        var shuffle = new ShuffleSpace(Seed: 42, SettleOrder: SettleOrder.Sequential);

        _output.WriteLine("Both transition \"ABCDE\" → \"12345\":\n");
        _output.WriteLine("  Prog   Fade      Shuffle");
        _output.WriteLine("  ----   ----      -------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var fadeResult = fade.Interpolate("ABCDE", "12345", p);
            var shuffleResult = shuffle.Interpolate("ABCDE", "12345", p);

            _output.WriteLine($"  {p:F1}    \"{fadeResult.Text}\"   \"{shuffleResult.Text}\"");
        }

        _output.WriteLine("\n✓ Fade: clean wipe | Shuffle: randomized settle");
    }

    [Fact]
    public void Edge_DifferentLengths()
    {
        _output.WriteLine("=== Edge Case: Different String Lengths ===\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.3f);

        _output.WriteLine("Short → Long (\"AB\" → \"LONGER\"):\n");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("AB", "LONGER", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\nLong → Short (\"LONGER\" → \"AB\"):\n");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("LONGER", "AB", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Edge_SingleCharacter()
    {
        _output.WriteLine("=== Edge Case: Single Character ===\n");

        var space = new FadeSpace();

        _output.WriteLine("\"A\" → \"Z\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("A", "Z", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Single char behaves like DirectSpace");
    }

    [Fact]
    public void PracticalUseCase_SlideTransition()
    {
        _output.WriteLine("=== Practical: Slide Presentation Transition ===\n");
        _output.WriteLine("Wipe transition between slide titles:\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.4f);

        string slide1 = "Introduction";
        string slide2 = "Conclusion  ";  // Padded to same length

        _output.WriteLine($"Slide 1: \"{slide1}\"");
        _output.WriteLine($"Slide 2: \"{slide2.Trim()}\"\n");

        for (float p = 0f; p <= 1f; p += 0.125f)
        {
            var result = space.Interpolate(slide1, slide2, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_MoodIndicator()
    {
        _output.WriteLine("=== Practical: Mood/Status Transition ===\n");
        _output.WriteLine("Visual mood indicator with center-out fade:\n");

        var space = new FadeSpace(Direction: FadeDirection.Center, Softness: 0.5f);

        string sad = "  :-(  ";
        string happy = "  :-)  ";

        _output.WriteLine("Sad → Happy:\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate(sad, happy, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void PracticalUseCase_MenuHighlight()
    {
        _output.WriteLine("=== Practical: Menu Selection Highlight ===\n");
        _output.WriteLine("Menu item highlighting with edge-inward sweep:\n");

        var space = new FadeSpace(Direction: FadeDirection.Edges, Softness: 0.4f);

        string normal = "[ Start Game ]";
        string highlighted = "> Start Game <";

        _output.WriteLine("Normal → Highlighted:\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate(normal, highlighted, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Analysis_CharacterStates()
    {
        _output.WriteLine("=== Analysis: Character States During Fade ===\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.5f);

        _output.WriteLine("Tracking character states at progress=0.5:\n");

        var result = space.Interpolate("ABCDE", "12345", 0.5f);

        _output.WriteLine($"Result: \"{result.Text}\"\n");
        _output.WriteLine("Character breakdown:");
        foreach (var charInfo in result.Characters)
        {
            _output.WriteLine($"  [{charInfo.SourceIndex}] '{charInfo.Character}' - State: {charInfo.State}, LocalProgress: {charInfo.LocalProgress:F2}");
        }
    }

    [Fact]
    public void Analysis_WavePosition()
    {
        _output.WriteLine("=== Analysis: Wave Position by Direction ===\n");
        _output.WriteLine("Which character changes at progress=0.5?\n");

        var directions = new[]
        {
            (FadeDirection.LeftToRight, "Left→Right"),
            (FadeDirection.RightToLeft, "Right→Left"),
            (FadeDirection.Center, "Center"),
            (FadeDirection.Edges, "Edges")
        };

        foreach (var (dir, name) in directions)
        {
            var space = new FadeSpace(Direction: dir, Softness: 0.1f);
            var result = space.Interpolate("ABCDEFGHI", "123456789", 0.5f);
            _output.WriteLine($"  {name,-12}: \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Wave position differs by direction at same progress");
    }

    [Fact]
    public void Summary_WhenToUseFadeSpace()
    {
        _output.WriteLine("=== WHEN TO USE FADE SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Slide/presentation transitions");
        _output.WriteLine("  • Clean wipe reveals");
        _output.WriteLine("  • Highlight/selection effects");
        _output.WriteLine("  • Text morphing with spatial awareness");
        _output.WriteLine("  • Center-out reveals (dramatic effect)");
        _output.WriteLine("  • Edge-in collapses");
        _output.WriteLine("  • Any effect needing directional sweep");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Random scrambles (use ShuffleSpace)");
        _output.WriteLine("  • Typing effects (use TypewriterSpace)");
        _output.WriteLine("  • Character-level transitions (use AsciiSpace)");
        _output.WriteLine("  • Instant switches (use DirectSpace)");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • Direction: LeftToRight, RightToLeft, Center, Edges");
        _output.WriteLine("  • Softness: 0=hard edge, 1=very gradual blend");
        _output.WriteLine("");
        _output.WriteLine("VISUAL METAPHOR:");
        _output.WriteLine("  Think of it like a curtain or wipe in video editing.");
        _output.WriteLine("  The direction controls which way the curtain moves.");
    }

    [Fact]
    public void Edge_EmptyStrings()
    {
        _output.WriteLine("=== Edge Case: Empty Strings ===\n");

        var space = new FadeSpace(Direction: FadeDirection.LeftToRight);

        _output.WriteLine("\"\" → \"APPEAR\":");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("", "APPEAR", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\" (len={result.Text.Length})");
        }

        _output.WriteLine("\n\"VANISH\" → \"\":");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("VANISH", "", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\" (len={result.Text.Length})");
        }
    }
}
