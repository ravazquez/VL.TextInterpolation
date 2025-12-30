using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of DirectSpace behavior.
/// 
/// DirectSpace is the simplest possible text interpolation - it just snaps
/// from source to target at a configurable threshold. No fancy transitions.
/// Think of it as a "hard cut" in video editing.
/// </summary>
public class DirectSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public DirectSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_SimpleSnap()
    {
        _output.WriteLine("=== DirectSpace: The Hard Cut ===\n");
        _output.WriteLine("DirectSpace doesn't interpolate - it SNAPS.\n");

        var space = new DirectSpace();  // Default threshold = 0.5

        _output.WriteLine("\"hello\" → \"world\" with default threshold (0.5):\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nNotice: Exactly one change - instant swap at 50%");
    }

    [Fact]
    public void Feature_CustomThreshold()
    {
        _output.WriteLine("=== Configurable Threshold ===\n");
        _output.WriteLine("Change WHEN the snap happens:\n");

        var thresholds = new[] { 0.0f, 0.25f, 0.5f, 0.75f, 1.0f };

        foreach (var threshold in thresholds)
        {
            var space = new DirectSpace(Threshold: threshold);
            _output.WriteLine($"Threshold = {threshold:F2}:");

            for (float p = 0f; p <= 1f; p += 0.25f)
            {
                var result = space.Interpolate("OLD", "NEW", p);
                _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Feature_StaticHelpers()
    {
        _output.WriteLine("=== Static Helpers: Immediate and AtEnd ===\n");

        var immediate = DirectSpace.Immediate;  // Threshold = 0
        var atEnd = DirectSpace.AtEnd;          // Threshold = 1

        _output.WriteLine("DirectSpace.Immediate (threshold = 0):");
        _output.WriteLine("Shows target as soon as progress > 0\n");
        for (float p = 0f; p <= 0.5f; p += 0.1f)
        {
            var result = immediate.Interpolate("A", "B", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nDirectSpace.AtEnd (threshold = 1):");
        _output.WriteLine("Shows source until progress >= 1\n");
        for (float p = 0.5f; p <= 1f; p += 0.1f)
        {
            var result = atEnd.Interpolate("A", "B", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Comparison_DirectVsOtherSpaces()
    {
        _output.WriteLine("=== DirectSpace vs Other Spaces ===\n");

        var direct = new DirectSpace();
        var ascii = new AsciiSpace();
        var alpha = new AlphabeticSpace();

        _output.WriteLine("Transition: \"a\" → \"z\"\n");
        _output.WriteLine("  Prog   Direct   ASCII   Alphabetic");
        _output.WriteLine("  ----   ------   -----   ----------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var directResult = direct.Interpolate("a", "z", p);
            var asciiResult = ascii.Interpolate("a", "z", p);
            var alphaResult = alpha.Interpolate("a", "z", p);

            _output.WriteLine($"  {p:F1}    \"{directResult.Text}\"      \"{asciiResult.Text}\"     \"{alphaResult.Text}\"");
        }

        _output.WriteLine("\n✓ DirectSpace: Just snaps (2 unique values)");
        _output.WriteLine("  AsciiSpace/AlphabeticSpace: Gradual transition (many values)");
    }

    [Fact]
    public void VisualEffect_MultilineTextCut()
    {
        _output.WriteLine("=== Visual Effect: Scene Card Transition ===\n");
        _output.WriteLine("Hard cut between two scene descriptions:\n");

        var space = new DirectSpace();

        string scene1 = "SCENE 1\nInterior - Day\nThe coffee shop";
        string scene2 = "SCENE 2\nExterior - Night\nThe dark alley";

        _output.WriteLine("Progress 0.4 (before cut):");
        _output.WriteLine(space.Interpolate(scene1, scene2, 0.4f).Text);
        _output.WriteLine("\n---cut---\n");
        _output.WriteLine("Progress 0.6 (after cut):");
        _output.WriteLine(space.Interpolate(scene1, scene2, 0.6f).Text);
    }

    [Fact]
    public void Edge_DifferentLengths()
    {
        _output.WriteLine("=== Edge Case: Different Lengths ===\n");

        var space = new DirectSpace();

        _output.WriteLine("Short → Long:");
        var result1 = space.Interpolate("Hi", "Hello World!", 0.4f);
        var result2 = space.Interpolate("Hi", "Hello World!", 0.6f);
        _output.WriteLine($"  [0.4] \"{result1.Text}\"");
        _output.WriteLine($"  [0.6] \"{result2.Text}\"\n");

        _output.WriteLine("Long → Short:");
        var result3 = space.Interpolate("Hello World!", "Hi", 0.4f);
        var result4 = space.Interpolate("Hello World!", "Hi", 0.6f);
        _output.WriteLine($"  [0.4] \"{result3.Text}\"");
        _output.WriteLine($"  [0.6] \"{result4.Text}\"\n");

        _output.WriteLine("✓ Length changes instantly at threshold - no gradual grow/shrink");
    }

    [Fact]
    public void Edge_EmptyStrings()
    {
        _output.WriteLine("=== Edge Case: Empty Strings ===\n");

        var space = new DirectSpace();

        _output.WriteLine("\"visible\" → \"\" (fade to nothing):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("visible", "", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\" (len={result.Text.Length})");
        }

        _output.WriteLine("\n\"\" → \"appear\" (appear from nothing):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("", "appear", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\" (len={result.Text.Length})");
        }
    }

    [Fact]
    public void PracticalUseCase_StateToggle()
    {
        _output.WriteLine("=== Practical: UI State Toggle ===\n");
        _output.WriteLine("Binary state indicators that snap:\n");

        var space = new DirectSpace();

        var states = new[]
        {
            ("OFF", "ON"),
            ("Paused", "Playing"),
            ("Disconnected", "Connected"),
            ("❌ Error", "✓ Success")
        };

        foreach (var (off, on) in states)
        {
            _output.WriteLine($"\"{off}\" ⟷ \"{on}\":");
            _output.WriteLine($"  [0.0] \"{space.Interpolate(off, on, 0.0f).Text}\"");
            _output.WriteLine($"  [0.5] \"{space.Interpolate(off, on, 0.5f).Text}\"");
            _output.WriteLine($"  [1.0] \"{space.Interpolate(off, on, 1.0f).Text}\"\n");
        }
    }

    [Fact]
    public void PracticalUseCase_LanguageSwitch()
    {
        _output.WriteLine("=== Practical: Language/Locale Switch ===\n");
        _output.WriteLine("Instant language change (no in-between gibberish):\n");

        var space = new DirectSpace();

        var translations = new[]
        {
            ("Hello, World!", "¡Hola, Mundo!"),
            ("Click here to continue", "Haga clic aquí para continuar"),
            ("日本語", "English"),
        };

        foreach (var (en, other) in translations)
        {
            _output.WriteLine($"\"{en}\" → \"{other}\":");
            _output.WriteLine($"  Before (0.49): \"{space.Interpolate(en, other, 0.49f).Text}\"");
            _output.WriteLine($"  After  (0.51): \"{space.Interpolate(en, other, 0.51f).Text}\"\n");
        }

        _output.WriteLine("✓ Clean switch - no garbled mixed text");
    }

    [Fact]
    public void PracticalUseCase_StaggeredReveal()
    {
        _output.WriteLine("=== Practical: Staggered Card Flip ===\n");
        _output.WriteLine("Using different thresholds for cascading reveals:\n");

        string[] secrets = { "K♠", "A♥", "Q♦", "J♣" };
        string hidden = "??";

        // Each card flips at different threshold
        var spaces = new[]
        {
            new DirectSpace(Threshold: 0.2f),
            new DirectSpace(Threshold: 0.4f),
            new DirectSpace(Threshold: 0.6f),
            new DirectSpace(Threshold: 0.8f),
        };

        _output.WriteLine("Cards flip one by one as progress increases:\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var display = new string[4];
            for (int i = 0; i < 4; i++)
            {
                display[i] = spaces[i].Interpolate(hidden, secrets[i], p).Text;
            }
            _output.WriteLine($"  [{p:F1}] | {string.Join(" | ", display)} |");
        }
    }

    [Fact]
    public void UseCaseComparison_WhenToUseDirect()
    {
        _output.WriteLine("=== WHEN Direct is Better Than Interpolated ===\n");

        var direct = new DirectSpace();
        var shuffle = new ShuffleSpace();

        _output.WriteLine("Example: Numeric display (don't want gibberish)\n");

        _output.WriteLine("ShuffleSpace (\"100\" → \"999\"):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = shuffle.Interpolate("100", "999", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\nDirectSpace (\"100\" → \"999\"):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = direct.Interpolate("100", "999", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Direct is cleaner when intermediate states don't make sense");
    }

    [Fact]
    public void Summary_WhenToUseDirectSpace()
    {
        _output.WriteLine("=== WHEN TO USE DIRECT SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Binary state indicators (ON/OFF, Yes/No)");
        _output.WriteLine("  • Language/locale switches");
        _output.WriteLine("  • Scene cuts (video editor style)");
        _output.WriteLine("  • When intermediate values are meaningless");
        _output.WriteLine("  • As baseline for testing/comparison");
        _output.WriteLine("  • Status messages that should not blend");
        _output.WriteLine("  • Legal/important text (don't interpolate!)");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Visual effects that need motion");
        _output.WriteLine("  • Smooth text morphing");
        _output.WriteLine("  • Typing/reveal effects");
        _output.WriteLine("  • Anything that benefits from in-between states");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • Threshold: When to snap (0=immediate, 0.5=middle, 1=at end)");
        _output.WriteLine("");
        _output.WriteLine("HELPERS:");
        _output.WriteLine("  • DirectSpace.Immediate - snap as soon as progress > 0");
        _output.WriteLine("  • DirectSpace.AtEnd - hold source until progress >= 1");
    }

    [Fact]
    public void Edge_ExactThresholdBoundary()
    {
        _output.WriteLine("=== Edge Case: Exact Threshold Boundary ===\n");
        _output.WriteLine("What happens exactly AT the threshold?\n");

        var space = new DirectSpace(Threshold: 0.5f);

        _output.WriteLine("Threshold = 0.5:");
        var progresses = new[] { 0.49f, 0.4999f, 0.5f, 0.5001f, 0.51f };
        
        foreach (var p in progresses)
        {
            var result = space.Interpolate("A", "B", p);
            _output.WriteLine($"  [{p:F4}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ At exactly threshold (0.5), shows TARGET (>= comparison)");
    }

    [Fact]
    public void Combination_WithEasing()
    {
        _output.WriteLine("=== DirectSpace with Easing ===\n");
        _output.WriteLine("Easing affects WHEN the threshold is crossed:\n");

        var direct = new DirectSpace(Threshold: 0.5f);
        
        // Simulate ease-in (slow start)
        Func<float, float> easeIn = t => t * t;
        // Simulate ease-out (slow end)  
        Func<float, float> easeOut = t => 1 - (1 - t) * (1 - t);

        _output.WriteLine("Linear progress vs Eased progress:");
        _output.WriteLine("  Prog   Linear   EaseIn   EaseOut");
        _output.WriteLine("  ----   ------   ------   -------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var linearResult = direct.Interpolate("A", "B", p);
            var easeInResult = direct.Interpolate("A", "B", easeIn(p));
            var easeOutResult = direct.Interpolate("A", "B", easeOut(p));

            _output.WriteLine($"  {p:F1}    \"{linearResult.Text}\"        \"{easeInResult.Text}\"        \"{easeOutResult.Text}\"");
        }

        _output.WriteLine("\nEaseIn delays the snap, EaseOut makes it happen earlier");
    }
}
