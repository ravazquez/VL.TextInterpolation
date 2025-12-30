using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of TypewriterSpace behavior.
/// 
/// TypewriterSpace simulates the classic typewriter/terminal effect:
/// 1. First half (0→0.5): Erase source text from right to left
/// 2. At 0.5: Text is fully erased (empty or cursor only)
/// 3. Second half (0.5→1): Type target text from left to right
/// 
/// This creates the familiar "delete and retype" animation.
/// </summary>
public class TypewriterSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public TypewriterSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_TwoPhases()
    {
        _output.WriteLine("=== TypewriterSpace: Two-Phase Animation ===\n");
        _output.WriteLine("Phase 1 (0→0.5): ERASE source from right");
        _output.WriteLine("Phase 2 (0.5→1): TYPE target from left\n");

        var space = new TypewriterSpace();

        _output.WriteLine("\"Hello\" → \"World\":\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("Hello", "World", p);
            string phase = p < 0.5f ? "ERASE" : "TYPE";
            _output.WriteLine($"  [{p:F1}] \"{result.Text,-10}\" ({phase})");
        }
    }

    [Fact]
    public void Feature_CursorCharacter()
    {
        _output.WriteLine("=== Cursor Character ===\n");
        _output.WriteLine("The cursor shows where typing/erasing is happening.\n");

        var withCursor = new TypewriterSpace(CursorChar: '|');
        var withBlock = new TypewriterSpace(CursorChar: '█');
        var noCursor = new TypewriterSpace(CursorChar: null);

        _output.WriteLine("Default cursor '|':");
        for (float p = 0.3f; p <= 0.7f; p += 0.1f)
        {
            var result = withCursor.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nBlock cursor '█':");
        for (float p = 0.3f; p <= 0.7f; p += 0.1f)
        {
            var result = withBlock.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nNo cursor (null):");
        for (float p = 0.3f; p <= 0.7f; p += 0.1f)
        {
            var result = noCursor.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Feature_EraseDirection()
    {
        _output.WriteLine("=== Erase Direction: Right to Left ===\n");
        _output.WriteLine("Characters are erased from the END of the source string.\n");

        var space = new TypewriterSpace();

        _output.WriteLine("Erasing \"ABCDE\" (first half only):\n");
        for (float p = 0f; p < 0.5f; p += 0.1f)
        {
            var result = space.Interpolate("ABCDE", "12345", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"  (chars: {result.Text.Replace("|", "").Length})");
        }

        _output.WriteLine("\n✓ Notice: E erased first, then D, then C...");
    }

    [Fact]
    public void Feature_TypeDirection()
    {
        _output.WriteLine("=== Type Direction: Left to Right ===\n");
        _output.WriteLine("Characters are typed from the START of the target string.\n");

        var space = new TypewriterSpace();

        _output.WriteLine("Typing \"12345\" (second half only):\n");
        for (float p = 0.5f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("ABCDE", "12345", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"  (chars: {result.Text.Replace("|", "").Length})");
        }

        _output.WriteLine("\n✓ Notice: 1 typed first, then 2, then 3...");
    }

    [Fact]
    public void VisualEffect_TerminalCommand()
    {
        _output.WriteLine("=== Visual Effect: Terminal Command Edit ===\n");
        _output.WriteLine("Simulating correcting a typo in a command:\n");

        var space = new TypewriterSpace(CursorChar: '█');

        string wrong = "git comit -m 'fix'";
        string right = "git commit -m 'fix'";

        _output.WriteLine($"From: \"{wrong}\"");
        _output.WriteLine($"To:   \"{right}\"\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(wrong, right, p);
            _output.WriteLine($"  $ {result.Text}");
        }
    }

    [Fact]
    public void VisualEffect_ChatMessage()
    {
        _output.WriteLine("=== Visual Effect: Chat Message Being Typed ===\n");
        _output.WriteLine("User typing a message:\n");

        var space = new TypewriterSpace(CursorChar: '|');

        string before = "";
        string message = "Hello! How are you?";

        for (float p = 0.5f; p <= 1f; p += 0.05f)
        {
            var result = space.Interpolate(before, message, p);
            _output.WriteLine($"  > {result.Text}");
        }
    }

    [Fact]
    public void Edge_EmptySource()
    {
        _output.WriteLine("=== Edge Case: Empty Source (Pure Typing) ===\n");
        _output.WriteLine("When source is empty, it's just typing:\n");

        var space = new TypewriterSpace();

        _output.WriteLine("\"\" → \"Hello\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("", "Hello", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ First half shows cursor, second half types");
    }

    [Fact]
    public void Edge_EmptyTarget()
    {
        _output.WriteLine("=== Edge Case: Empty Target (Pure Erasing) ===\n");
        _output.WriteLine("When target is empty, it's just erasing:\n");

        var space = new TypewriterSpace();

        _output.WriteLine("\"Goodbye\" → \"\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("Goodbye", "", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ First half erases, second half stays empty");
    }

    [Fact]
    public void Edge_DifferentLengths()
    {
        _output.WriteLine("=== Edge Case: Very Different Lengths ===\n");

        var space = new TypewriterSpace();

        _output.WriteLine("Short → Long:");
        _output.WriteLine("\"Hi\" → \"Hello there, how are you?\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("Hi", "Hello there, how are you?", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nLong → Short:");
        _output.WriteLine("\"A very long sentence here\" → \"OK\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("A very long sentence here", "OK", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Comparison_TypewriterVsDirect()
    {
        _output.WriteLine("=== TypewriterSpace vs DirectSpace ===\n");

        var typewriter = new TypewriterSpace(CursorChar: null);
        var direct = new DirectSpace();

        _output.WriteLine("Both transition \"OLD\" → \"NEW\":\n");
        _output.WriteLine("  Prog   Typewriter   Direct");
        _output.WriteLine("  ----   ----------   ------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var typeResult = typewriter.Interpolate("OLD", "NEW", p);
            var directResult = direct.Interpolate("OLD", "NEW", p);

            _output.WriteLine($"  {p:F1}    \"{typeResult.Text,-10}\" \"{directResult.Text}\"");
        }

        _output.WriteLine("\n✓ Typewriter has gradual reveal, Direct just snaps");
    }

    [Fact]
    public void Comparison_TypewriterVsShuffleSameLength()
    {
        _output.WriteLine("=== TypewriterSpace vs ShuffleSpace (same length) ===\n");

        var typewriter = new TypewriterSpace(CursorChar: null);
        var shuffle = new ShuffleSpace(Seed: 42);

        _output.WriteLine("Both transition \"AAAA\" → \"ZZZZ\":\n");
        _output.WriteLine("  Prog   Typewriter   Shuffle");
        _output.WriteLine("  ----   ----------   -------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var typeResult = typewriter.Interpolate("AAAA", "ZZZZ", p);
            var shuffleResult = shuffle.Interpolate("AAAA", "ZZZZ", p);

            _output.WriteLine($"  {p:F1}    \"{typeResult.Text,-10}\" \"{shuffleResult.Text}\"");
        }

        _output.WriteLine("\n✓ Typewriter: linear char-by-char");
        _output.WriteLine("  Shuffle: random with settling");
    }

    [Fact]
    public void PracticalUseCase_PasswordField()
    {
        _output.WriteLine("=== Practical: Password Field Reveal ===\n");
        _output.WriteLine("Toggle show/hide password:\n");

        var space = new TypewriterSpace(CursorChar: null);

        string masked = "••••••••";
        string revealed = "secret42";

        _output.WriteLine("Hide → Show:");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate(masked, revealed, p);
            _output.WriteLine($"  [{p:F1}] [{result.Text}]");
        }
    }

    [Fact]
    public void PracticalUseCase_StatusMessages()
    {
        _output.WriteLine("=== Practical: Rotating Status Messages ===\n");
        _output.WriteLine("Status indicator cycling through states:\n");

        var space = new TypewriterSpace(CursorChar: '|');

        var statuses = new[]
        {
            "Loading...",
            "Processing data...",
            "Almost done...",
            "Complete!"
        };

        for (int i = 0; i < statuses.Length - 1; i++)
        {
            _output.WriteLine($"\n{statuses[i]} → {statuses[i + 1]}:");
            for (float p = 0f; p <= 1f; p += 0.25f)
            {
                var result = space.Interpolate(statuses[i], statuses[i + 1], p);
                _output.WriteLine($"  {result.Text}");
            }
        }
    }

    [Fact]
    public void PracticalUseCase_CodeComment()
    {
        _output.WriteLine("=== Practical: Editing Code Comment ===\n");

        var space = new TypewriterSpace(CursorChar: '|');

        string old = "// TODO: fix this";
        string updated = "// DONE: fixed!";

        _output.WriteLine($"Old:     \"{old}\"");
        _output.WriteLine($"Updated: \"{updated}\"\n");

        for (float p = 0f; p <= 1f; p += 0.125f)
        {
            var result = space.Interpolate(old, updated, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Analysis_ProgressSplitPoint()
    {
        _output.WriteLine("=== Analysis: The 0.5 Split Point ===\n");
        _output.WriteLine("Progress 0.5 is the transition between phases:\n");

        var space = new TypewriterSpace(CursorChar: '|');

        var progresses = new[] { 0.48f, 0.49f, 0.50f, 0.51f, 0.52f };

        foreach (var p in progresses)
        {
            var result = space.Interpolate("ABC", "XYZ", p);
            string phase = p < 0.5f ? "ERASING" : "TYPING";
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\" ({phase})");
        }

        _output.WriteLine("\n✓ At exactly 0.5, we start typing (phase changes)");
    }

    [Fact]
    public void Summary_WhenToUseTypewriterSpace()
    {
        _output.WriteLine("=== WHEN TO USE TYPEWRITER SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Terminal/console text simulation");
        _output.WriteLine("  • Chat message typing indicators");
        _output.WriteLine("  • Text editor 'delete and retype' effects");
        _output.WriteLine("  • Command line interfaces");
        _output.WriteLine("  • Retro/vintage text effects");
        _output.WriteLine("  • Status message transitions");
        _output.WriteLine("  • Form field hints/placeholders");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Morphing effects (use AsciiSpace/ShuffleSpace)");
        _output.WriteLine("  • When you want to see both texts mix");
        _output.WriteLine("  • Instant switches (use DirectSpace)");
        _output.WriteLine("  • When length changes should be gradual");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • CursorChar: The blinking cursor ('|', '█', '_', or null)");
        _output.WriteLine("  • EraseToEmpty: Whether to erase to empty (true) or spaces");
        _output.WriteLine("");
        _output.WriteLine("BEHAVIOR:");
        _output.WriteLine("  • 0.0 → 0.5: Erase source right-to-left");
        _output.WriteLine("  • 0.5: Empty (or cursor only)");
        _output.WriteLine("  • 0.5 → 1.0: Type target left-to-right");
    }

    [Fact]
    public void Edge_SingleCharacter()
    {
        _output.WriteLine("=== Edge Case: Single Character Strings ===\n");

        var space = new TypewriterSpace();

        _output.WriteLine("\"A\" → \"B\":\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("A", "B", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nNote: Cursor appears during transition");
    }

    [Fact]
    public void Edge_SameSourceAndTarget()
    {
        _output.WriteLine("=== Edge Case: Same Source and Target ===\n");

        var space = new TypewriterSpace();

        _output.WriteLine("\"same\" → \"same\":\n");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("same", "same", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Still does the full erase/type cycle");
        _output.WriteLine("  (Base class optimization might short-circuit this)");
    }
}
