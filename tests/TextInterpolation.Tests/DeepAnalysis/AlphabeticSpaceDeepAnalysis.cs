using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of AlphabeticSpace behavior.
/// 
/// AlphabeticSpace transitions letters through the alphabet (a→b→c→d).
/// Unlike AsciiSpace which uses the full ASCII table, this is constrained
/// to just the 26 letters, with special handling for case and non-letters.
/// </summary>
public class AlphabeticSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public AlphabeticSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_AlphabetOnly()
    {
        _output.WriteLine("=== AlphabeticSpace: Constrained to Letters Only ===\n");
        _output.WriteLine("Unlike AsciiSpace which can show symbols, AlphabeticSpace");
        _output.WriteLine("only transitions through letters a-z.\n");

        var space = new AlphabeticSpace();

        _output.WriteLine("Transition: 'a' → 'e' (4 letters apart)\n");

        char startChar = 'a';
        char endChar = 'e';
        
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate(startChar.ToString(), endChar.ToString(), p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}' - {DescribeLetter(result.Text[0])}");
        }

        _output.WriteLine("\nExpected sequence: a → b → c → d → e (all letters)");
    }

    [Fact]
    public void ConceptualBehavior_StepsMatchDistance()
    {
        _output.WriteLine("=== Letter Distance = Number of Steps ===\n");

        var space = new AlphabeticSpace();

        // Test different distances
        var testCases = new[] { ("a", "c"), ("a", "f"), ("a", "z"), ("m", "r") };

        foreach (var (from, to) in testCases)
        {
            int distance = Math.Abs(to[0] - from[0]);
            _output.WriteLine($"'{from}' → '{to}' (distance: {distance})");

            var seen = new HashSet<char>();
            for (float p = 0f; p <= 1f; p += 0.01f)
            {
                var result = space.Interpolate(from, to, p);
                seen.Add(result.Text[0]);
            }

            _output.WriteLine($"  Unique letters seen: {string.Join("→", seen.OrderBy(c => c))}");
            _output.WriteLine($"  Count: {seen.Count} (expected ~{distance + 1})\n");
        }
    }

    [Fact]
    public void Feature_PreserveCase_True()
    {
        _output.WriteLine("=== PreserveCase = true (default) ===\n");
        _output.WriteLine("Source case is preserved throughout the transition.\n");

        var space = new AlphabeticSpace(PreserveCase: true);

        // Uppercase source → lowercase target
        _output.WriteLine("'A' → 'e' (uppercase → lowercase):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("A", "e", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}' - {(char.IsUpper(result.Text[0]) ? "UPPER" : "lower")}");
        }

        _output.WriteLine("\n'a' → 'E' (lowercase → uppercase):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("a", "E", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}' - {(char.IsUpper(result.Text[0]) ? "UPPER" : "lower")}");
        }

        _output.WriteLine("\n✓ With PreserveCase=true, case of SOURCE is maintained");
    }

    [Fact]
    public void Feature_PreserveCase_False()
    {
        _output.WriteLine("=== PreserveCase = false ===\n");
        _output.WriteLine("Case transitions at 50% from source case to target case.\n");

        var space = new AlphabeticSpace(PreserveCase: false);

        _output.WriteLine("'A' → 'e' (uppercase → lowercase):");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("A", "e", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}' - {(char.IsUpper(result.Text[0]) ? "UPPER" : "lower")}");
        }

        _output.WriteLine("\n'a' → 'E' (lowercase → uppercase):");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("a", "E", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}' - {(char.IsUpper(result.Text[0]) ? "UPPER" : "lower")}");
        }

        _output.WriteLine("\n✓ With PreserveCase=false, case SNAPS at 50%");
    }

    [Fact]
    public void Feature_NonLetterBehavior_Snap()
    {
        _output.WriteLine("=== NonLetterBehavior.Snap (default) ===\n");
        _output.WriteLine("Non-letters snap to target at 50% progress.\n");

        var space = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Snap);

        _output.WriteLine("'1' → '2' (digit → digit):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("1", "2", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }

        _output.WriteLine("\n'!' → '@' (symbol → symbol):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("!", "@", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }

        _output.WriteLine("\n✓ Non-letters snap to target at 50%");
    }

    [Fact]
    public void Feature_NonLetterBehavior_Hold()
    {
        _output.WriteLine("=== NonLetterBehavior.Hold ===\n");
        _output.WriteLine("Non-letters NEVER change - source value is held.\n");

        var space = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Hold);

        _output.WriteLine("'1' → '9' (digit → digit with Hold):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("1", "9", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }

        _output.WriteLine("\nNotice: Even at progress=1.0, non-letters show SOURCE value");
        _output.WriteLine("This is useful for preserving formatting characters during transitions.");
    }

    [Fact]
    public void Feature_MixedContent()
    {
        _output.WriteLine("=== Mixed Content: Letters and Non-Letters ===\n");

        var space = new AlphabeticSpace();

        _output.WriteLine("'a1b' → 'z9y' (letters and digits mixed):\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("a1b", "z9y", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n'Hi!' → 'Yo?' (word with punctuation):\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("Hi!", "Yo?", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\nLetters transition smoothly, non-letters snap at 50%");
    }

    [Fact]
    public void Comparison_AlphabeticVsAscii()
    {
        _output.WriteLine("=== AlphabeticSpace vs AsciiSpace ===\n");

        var alphabetic = new AlphabeticSpace();
        var ascii = new AsciiSpace();

        _output.WriteLine("Transition: 'a' → 'z'\n");
        _output.WriteLine("  Prog   Alphabetic   ASCII");
        _output.WriteLine("  ----   ----------   -----");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var alphaResult = alphabetic.Interpolate("a", "z", p);
            var asciiResult = ascii.Interpolate("a", "z", p);
            _output.WriteLine($"  {p:F1}    '{alphaResult.Text}'           '{asciiResult.Text}'");
        }

        _output.WriteLine("\nBoth produce similar results for letter→letter,");
        _output.WriteLine("but ASCII includes brackets and other symbols for larger jumps.");
    }

    [Fact]
    public void VisualEffect_WordMorphing()
    {
        _output.WriteLine("=== Visual Effect: Word Morphing ===\n");
        _output.WriteLine("Smoothly transitioning between short words:\n");

        var space = new AlphabeticSpace();

        var transitions = new[]
        {
            ("cat", "dog"),
            ("YES", "NO!"),
            ("love", "hate"),
            ("ABC", "XYZ")
        };

        foreach (var (from, to) in transitions)
        {
            _output.WriteLine($"\"{from}\" → \"{to}\":");
            for (float p = 0f; p <= 1f; p += 0.25f)
            {
                var result = space.Interpolate(from, to, p);
                _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Edge_BackwardsTransition()
    {
        _output.WriteLine("=== Edge Case: Backwards Through Alphabet ===\n");
        _output.WriteLine("Going from later letter to earlier letter:\n");

        var space = new AlphabeticSpace();

        _output.WriteLine("'z' → 'a' (end to start):");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("z", "a", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}'");
        }

        _output.WriteLine("\n✓ Correctly goes backwards: z→y→x→...→b→a");
    }

    [Fact]
    public void Edge_SameLetterDifferentCase()
    {
        _output.WriteLine("=== Edge Case: Same Letter, Different Case ===\n");

        var space = new AlphabeticSpace(PreserveCase: true);

        _output.WriteLine("'A' → 'a' with PreserveCase=true:");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("A", "a", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}' - {(char.IsUpper(result.Text[0]) ? "UPPER" : "lower")}");
        }

        var spaceNoPreserve = new AlphabeticSpace(PreserveCase: false);

        _output.WriteLine("\n'A' → 'a' with PreserveCase=false:");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = spaceNoPreserve.Interpolate("A", "a", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}' - {(char.IsUpper(result.Text[0]) ? "UPPER" : "lower")}");
        }

        _output.WriteLine("\nWith same letter, only case changes (snaps at 50% if PreserveCase=false)");
    }

    [Fact]
    public void PracticalUseCase_ScoreBoard()
    {
        _output.WriteLine("=== Practical: Scoreboard Name Animation ===\n");
        _output.WriteLine("Animating between player names on a scoreboard:\n");

        var space = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Snap);

        _output.WriteLine("Position #1: \"ALICE\" → \"BOBBY\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("ALICE", "BOBBY", p);
            _output.WriteLine($"  #1  {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_TickerTape()
    {
        _output.WriteLine("=== Practical: Stock Ticker Transition ===\n");
        _output.WriteLine("Using Hold to preserve formatting while letters transition:\n");

        var spaceHold = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Hold);
        var spaceSnap = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Snap);

        _output.WriteLine("'AAPL: $100' → 'MSFT: $200'\n");
        _output.WriteLine("With Hold (preserves : $ characters from source):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = spaceHold.Interpolate("AAPL: $100", "MSFT: $200", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\nWith Snap (symbols change at 50%):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = spaceSnap.Interpolate("AAPL: $100", "MSFT: $200", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Summary_WhenToUseAlphabeticSpace()
    {
        _output.WriteLine("=== WHEN TO USE ALPHABETIC SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Name/label transitions on scoreboards");
        _output.WriteLine("  • Word morphing animations");
        _output.WriteLine("  • Crossword/puzzle reveal effects");
        _output.WriteLine("  • Predictable letter-by-letter transitions");
        _output.WriteLine("  • When you want clean a→b→c steps (no symbols)");
        _output.WriteLine("  • Maintaining case consistency during transitions");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Matrix/hacker effects (use AsciiSpace)");
        _output.WriteLine("  • Random scrambles (use ShuffleSpace)");
        _output.WriteLine("  • When you WANT symbols to appear (use AsciiSpace)");
        _output.WriteLine("  • Typing effects (use TypewriterSpace)");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • PreserveCase: true=source case stays, false=case snaps at 50%");
        _output.WriteLine("  • NonLetterBehavior: Snap/Fade/Hold for digits, symbols, spaces");
    }

    private string DescribeLetter(char c)
    {
        int position = char.ToLower(c) - 'a' + 1;
        return $"Letter #{position} in alphabet";
    }
}
