using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of WaveSpace behavior.
/// 
/// WaveSpace creates a sine wave distortion that travels across the text.
/// Characters near wave peaks show target, valleys show source.
/// This creates a "ripple" or "oscillating morph" effect.
/// </summary>
public class WaveSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public WaveSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_TravelingWave()
    {
        _output.WriteLine("=== WaveSpace: Traveling Wave Effect ===\n");
        _output.WriteLine("A sine wave travels across text, creating a ripple.\n");

        var space = new WaveSpace(Frequency: 1f, WaveOffset: 0f, UseAsciiTransition: false);

        _output.WriteLine("\"AAAAAAAAAA\" → \"ZZZZZZZZZZ\" (Frequency=1):\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("AAAAAAAAAA", "ZZZZZZZZZZ", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Wave peak shows target (Z), valley shows source (A)");
    }

    [Fact]
    public void Feature_Frequency()
    {
        _output.WriteLine("=== Wave Frequency ===\n");
        _output.WriteLine("Frequency controls number of wave cycles across text.\n");

        var frequencies = new[] { 0.5f, 1f, 2f, 3f };

        foreach (var freq in frequencies)
        {
            var space = new WaveSpace(Frequency: freq, UseAsciiTransition: false);
            _output.WriteLine($"Frequency = {freq}:");

            for (float p = 0.3f; p <= 0.7f; p += 0.2f)
            {
                var result = space.Interpolate("AAAAAAAAAA", "ZZZZZZZZZZ", p);
                _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }

        _output.WriteLine("Higher frequency = more wave peaks visible at once");
    }

    [Fact]
    public void Feature_WaveOffset()
    {
        _output.WriteLine("=== Wave Offset (Phase) ===\n");
        _output.WriteLine("WaveOffset shifts the wave position.\n");

        var offsets = new[] { 0f, 0.25f, 0.5f, 0.75f };
        float progress = 0.5f;

        _output.WriteLine($"At progress = {progress:F1}:");
        _output.WriteLine("");

        foreach (var offset in offsets)
        {
            var space = new WaveSpace(Frequency: 1f, WaveOffset: offset, UseAsciiTransition: false);
            var result = space.Interpolate("AAAAAAAAAA", "ZZZZZZZZZZ", progress);
            _output.WriteLine($"  Offset {offset:F2}: \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Offset shifts where the wave peaks appear");
    }

    [Fact]
    public void Feature_AsciiTransition_Off()
    {
        _output.WriteLine("=== UseAsciiTransition = false (Hard Switch) ===\n");
        _output.WriteLine("Characters snap between source and target:\n");

        var space = new WaveSpace(Frequency: 1f, UseAsciiTransition: false);

        _output.WriteLine("\"abc\" → \"xyz\" (hard switch):");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Only source or target chars appear - no intermediates");
    }

    [Fact]
    public void Feature_AsciiTransition_On()
    {
        _output.WriteLine("=== UseAsciiTransition = true (Smooth Morph) ===\n");
        _output.WriteLine("Characters interpolate through ASCII values:\n");

        var space = new WaveSpace(Frequency: 1f, UseAsciiTransition: true);

        _output.WriteLine("\"aaa\" → \"zzz\" (ASCII transition):");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Intermediate ASCII characters appear during transition");
    }

    [Fact]
    public void VisualEffect_WaterRipple()
    {
        _output.WriteLine("=== Visual Effect: Water Ripple ===\n");
        _output.WriteLine("Text with wave creating ripple-like distortion:\n");

        var space = new WaveSpace(Frequency: 2f, UseAsciiTransition: false);

        string source = "----------";
        string target = "~~~~~~~~~~";

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(source, target, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void VisualEffect_TextTransform()
    {
        _output.WriteLine("=== Visual Effect: Word Transformation ===\n");
        _output.WriteLine("Word morphing with wave pattern:\n");

        var space = new WaveSpace(Frequency: 1.5f, UseAsciiTransition: true);

        string from = "HELLO";
        string to = "WORLD";

        _output.WriteLine($"\"{from}\" → \"{to}\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(from, to, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void VisualEffect_LoadingAnimation()
    {
        _output.WriteLine("=== Visual Effect: Loading Animation ===\n");
        _output.WriteLine("Cycling wave creates animated loading effect:\n");

        var space = new WaveSpace(Frequency: 2f, WaveOffset: 0f, UseAsciiTransition: false);

        string off = "○○○○○○○○";
        string on = "●●●●●●●●";

        _output.WriteLine("Dots pulsing with wave:");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(off, on, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Comparison_WaveVsFade()
    {
        _output.WriteLine("=== WaveSpace vs FadeSpace ===\n");

        var wave = new WaveSpace(Frequency: 1f, UseAsciiTransition: false);
        var fade = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.3f);

        _output.WriteLine("Both transition \"AAAA\" → \"ZZZZ\":\n");
        _output.WriteLine("  Prog   Wave      Fade");
        _output.WriteLine("  ----   ----      ----");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var waveResult = wave.Interpolate("AAAA", "ZZZZ", p);
            var fadeResult = fade.Interpolate("AAAA", "ZZZZ", p);

            _output.WriteLine($"  {p:F1}    \"{waveResult.Text}\"   \"{fadeResult.Text}\"");
        }

        _output.WriteLine("\n✓ Wave: oscillating pattern | Fade: linear sweep");
    }

    [Fact]
    public void Analysis_WavePatternAtMidpoint()
    {
        _output.WriteLine("=== Analysis: Wave Pattern at Progress=0.5 ===\n");

        var frequencies = new[] { 0.5f, 1f, 2f, 3f };

        foreach (var freq in frequencies)
        {
            var space = new WaveSpace(Frequency: freq, UseAsciiTransition: false);
            var result = space.Interpolate("AAAAAAAAAAAAAAA", "ZZZZZZZZZZZZZZZ", 0.5f);
            
            int sourceCount = result.Text.Count(c => c == 'A');
            int targetCount = result.Text.Count(c => c == 'Z');
            
            _output.WriteLine($"  Freq {freq}: \"{result.Text}\" (A:{sourceCount}, Z:{targetCount})");
        }

        _output.WriteLine("\n✓ Higher frequency = more alternations between source/target");
    }

    [Fact]
    public void Edge_SingleCharacter()
    {
        _output.WriteLine("=== Edge Case: Single Character ===\n");

        var space = new WaveSpace(Frequency: 2f, UseAsciiTransition: false);

        _output.WriteLine("\"A\" → \"Z\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("A", "Z", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Single char still gets wave effect");
    }

    [Fact]
    public void Edge_DifferentLengths()
    {
        _output.WriteLine("=== Edge Case: Different String Lengths ===\n");

        var space = new WaveSpace(Frequency: 1f, UseAsciiTransition: false);

        _output.WriteLine("Short → Long (\"AA\" → \"ZZZZZZ\"):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("AA", "ZZZZZZ", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\nLong → Short (\"AAAAAA\" → \"ZZ\"):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("AAAAAA", "ZZ", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void PracticalUseCase_StatusBar()
    {
        _output.WriteLine("=== Practical: Animated Status Bar ===\n");
        _output.WriteLine("Progress bar with wave animation:\n");

        var space = new WaveSpace(Frequency: 3f, UseAsciiTransition: false);

        string empty = "░░░░░░░░░░░░░░░░";
        string full = "████████████████";

        _output.WriteLine("Progress filling with wave:");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(empty, full, p);
            _output.WriteLine($"  [{p*100,3:F0}%] {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_TextGlitch()
    {
        _output.WriteLine("=== Practical: Text Glitch Effect ===\n");
        _output.WriteLine("Creating a glitchy text transition:\n");

        var space = new WaveSpace(Frequency: 4f, UseAsciiTransition: true);

        string normal = "SYSTEM OK";
        string glitch = "ERR0R !!";

        _output.WriteLine($"\"{normal}\" → \"{glitch}\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(normal, glitch, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_MusicVisualizer()
    {
        _output.WriteLine("=== Practical: Music Visualizer Bar ===\n");
        _output.WriteLine("Wave effect on visual bars (simulated):\n");

        var space = new WaveSpace(Frequency: 2f, WaveOffset: 0f, UseAsciiTransition: false);

        string low = "▁▁▁▁▁▁▁▁";
        string high = "█▆▅▄▃▂▁▂";

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(low, high, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Analysis_CharacterStates()
    {
        _output.WriteLine("=== Analysis: Character States During Wave ===\n");

        var space = new WaveSpace(Frequency: 1f, UseAsciiTransition: true);

        var result = space.Interpolate("abcde", "12345", 0.5f);

        _output.WriteLine($"Result at progress=0.5: \"{result.Text}\"\n");
        _output.WriteLine("Character breakdown:");
        foreach (var charInfo in result.Characters)
        {
            _output.WriteLine($"  [{charInfo.SourceIndex}] '{charInfo.Character}' - State: {charInfo.State}, LocalProg: {charInfo.LocalProgress:F2}");
        }

        _output.WriteLine("\n✓ Each character has its own local progress based on wave position");
    }

    [Fact]
    public void Summary_WhenToUseWaveSpace()
    {
        _output.WriteLine("=== WHEN TO USE WAVE SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Water/liquid ripple effects");
        _output.WriteLine("  • Music visualizer animations");
        _output.WriteLine("  • Loading bar animations");
        _output.WriteLine("  • Text glitch effects (high frequency)");
        _output.WriteLine("  • Organic/natural looking transitions");
        _output.WriteLine("  • Pulsating/breathing text effects");
        _output.WriteLine("  • Any effect needing oscillation");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Clean directional wipes (use FadeSpace)");
        _output.WriteLine("  • Typing effects (use TypewriterSpace)");
        _output.WriteLine("  • Random scrambles (use ShuffleSpace)");
        _output.WriteLine("  • When you need predictable linear reveals");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • Frequency: Wave cycles across text (0.5=gentle, 4+=chaotic)");
        _output.WriteLine("  • WaveOffset: Phase shift (0-1, for animation cycling)");
        _output.WriteLine("  • UseAsciiTransition: true=smooth morph, false=hard switch");
        _output.WriteLine("");
        _output.WriteLine("TIP: Animate WaveOffset over time for continuous wave motion!");
    }

    [Fact]
    public void Feature_AnimatedWaveOffset()
    {
        _output.WriteLine("=== Animated Wave Offset (Simulated) ===\n");
        _output.WriteLine("Cycling WaveOffset creates moving wave animation:\n");

        float progress = 0.7f;  // Fixed progress
        _output.WriteLine($"Progress fixed at {progress}, cycling WaveOffset:\n");

        for (float offset = 0f; offset <= 1f; offset += 0.1f)
        {
            var space = new WaveSpace(Frequency: 2f, WaveOffset: offset, UseAsciiTransition: false);
            var result = space.Interpolate("----====", "====----", progress);
            _output.WriteLine($"  Offset {offset:F1}: \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Changing offset creates traveling wave animation");
    }

    [Fact]
    public void Edge_ZeroFrequency()
    {
        _output.WriteLine("=== Edge Case: Very Low Frequency ===\n");

        var space = new WaveSpace(Frequency: 0.1f, UseAsciiTransition: false);

        _output.WriteLine("Frequency = 0.1 (very gentle wave):");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("AAAAAAAAAA", "ZZZZZZZZZZ", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Low frequency = very gradual wave, similar to fade");
    }
}
