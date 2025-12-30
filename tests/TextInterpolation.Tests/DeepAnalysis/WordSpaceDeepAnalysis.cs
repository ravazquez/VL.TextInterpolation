using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of WordSpace behavior.
/// 
/// WordSpace operates at the word level - each word transitions as a unit
/// using an inner space for the character-level animation. Words can be
/// staggered in different orders (sequential, random, etc.).
/// 
/// Think of it as a "higher-level" space that orchestrates word transitions.
/// </summary>
public class WordSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public WordSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_WordByWord()
    {
        _output.WriteLine("=== WordSpace: Word-Level Transitions ===\n");
        _output.WriteLine("Each word transitions as a complete unit.\n");

        var space = new WordSpace(
            InnerSpace: new DirectSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 1f
        );

        _output.WriteLine("\"one two three\" → \"AAA BBB CCC\":\n");

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("one two three", "AAA BBB CCC", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Each word flips one at a time (sequential order)");
    }

    [Fact]
    public void Feature_WordOrders()
    {
        _output.WriteLine("=== Word Transition Orders ===\n");

        var orders = new[]
        {
            (SettleOrder.Sequential, "Sequential"),
            (SettleOrder.ReverseSequential, "Reverse Sequential"),
            (SettleOrder.Simultaneous, "Simultaneous"),
            (SettleOrder.OutsideIn, "Outside In"),
            (SettleOrder.InsideOut, "Inside Out"),
            (SettleOrder.Random, "Random")
        };

        foreach (var (order, name) in orders)
        {
            var space = new WordSpace(
                InnerSpace: new DirectSpace(),
                WordOrder: order,
                Spread: 1f
            );

            _output.WriteLine($"{name}:");
            for (float p = 0.2f; p <= 0.8f; p += 0.2f)
            {
                var result = space.Interpolate("A B C D E", "1 2 3 4 5", p);
                _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Feature_SpreadParameter()
    {
        _output.WriteLine("=== Spread Parameter ===\n");
        _output.WriteLine("Controls how staggered word transitions are.\n");

        var spreads = new[] { 0f, 0.3f, 0.7f, 1f };

        foreach (var spread in spreads)
        {
            var space = new WordSpace(
                InnerSpace: new DirectSpace(),
                WordOrder: SettleOrder.Sequential,
                Spread: spread
            );

            _output.WriteLine($"Spread = {spread}:");
            for (float p = 0f; p <= 1f; p += 0.25f)
            {
                var result = space.Interpolate("A B C D", "1 2 3 4", p);
                _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }

        _output.WriteLine("Spread=0: All words transition together");
        _output.WriteLine("Spread=1: Words fully staggered");
    }

    [Fact]
    public void Feature_InnerSpace_Direct()
    {
        _output.WriteLine("=== Inner Space: DirectSpace ===\n");
        _output.WriteLine("Words snap instantly from source to target:\n");

        var space = new WordSpace(
            InnerSpace: new DirectSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.8f
        );

        _output.WriteLine("\"hello world\" → \"goodbye earth\":");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("hello world", "goodbye earth", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Feature_InnerSpace_Shuffle()
    {
        _output.WriteLine("=== Inner Space: ShuffleSpace ===\n");
        _output.WriteLine("Each word shuffles when it transitions:\n");

        var space = new WordSpace(
            InnerSpace: new ShuffleSpace(Seed: 42),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.8f
        );

        _output.WriteLine("\"cat dog\" → \"one two\":");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("cat dog", "one two", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Feature_InnerSpace_Typewriter()
    {
        _output.WriteLine("=== Inner Space: TypewriterSpace ===\n");
        _output.WriteLine("Each word types out when it transitions:\n");

        var space = new WordSpace(
            InnerSpace: new TypewriterSpace(CursorChar: '|'),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.8f
        );

        _output.WriteLine("\"OLD NEW\" → \"XXX YYY\":");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("OLD NEW", "XXX YYY", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void VisualEffect_SentenceTransition()
    {
        _output.WriteLine("=== Visual Effect: Sentence Transition ===\n");
        _output.WriteLine("Morphing one sentence into another:\n");

        var space = new WordSpace(
            InnerSpace: new ShuffleSpace(Seed: 123),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.7f
        );

        string from = "The quick brown fox";
        string to = "A slow red wolf";

        _output.WriteLine($"\"{from}\" → \"{to}\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(from, to, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Edge_DifferentWordCounts()
    {
        _output.WriteLine("=== Edge Case: Different Word Counts ===\n");

        var space = new WordSpace(
            InnerSpace: new DirectSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.8f
        );

        _output.WriteLine("Fewer → More words (\"A B\" → \"X Y Z W\"):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("A B", "X Y Z W", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\nMore → Fewer words (\"A B C D\" → \"X Y\"):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("A B C D", "X Y", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Edge_SingleWord()
    {
        _output.WriteLine("=== Edge Case: Single Word ===\n");

        var space = new WordSpace(
            InnerSpace: new AsciiSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.8f
        );

        _output.WriteLine("\"hello\" → \"world\":");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Single word: just uses inner space directly");
    }

    [Fact]
    public void Edge_EmptyStrings()
    {
        _output.WriteLine("=== Edge Case: Empty Strings ===\n");

        var space = new WordSpace(
            InnerSpace: new DirectSpace(),
            Spread: 0.7f
        );

        _output.WriteLine("\"\" → \"appear soon\":");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("", "appear soon", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n\"vanish now\" → \"\":");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("vanish now", "", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Comparison_WordVsCharacter()
    {
        _output.WriteLine("=== WordSpace vs Character-Level Space ===\n");

        var wordSpace = new WordSpace(
            InnerSpace: new DirectSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.8f
        );
        var charSpace = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.3f);

        _output.WriteLine("\"AAA BBB CCC\" → \"111 222 333\":\n");
        _output.WriteLine("  Prog   WordSpace              FadeSpace");
        _output.WriteLine("  ----   ---------              ---------");

        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var wordResult = wordSpace.Interpolate("AAA BBB CCC", "111 222 333", p);
            var charResult = charSpace.Interpolate("AAA BBB CCC", "111 222 333", p);
            _output.WriteLine($"  {p:F2}   \"{wordResult.Text,-15}\" \"{charResult.Text}\"");
        }

        _output.WriteLine("\n✓ WordSpace: whole words flip | FadeSpace: char-by-char sweep");
    }

    [Fact]
    public void PracticalUseCase_MenuNavigation()
    {
        _output.WriteLine("=== Practical: Menu Item Navigation ===\n");
        _output.WriteLine("Transitioning between menu options:\n");

        var space = new WordSpace(
            InnerSpace: new TypewriterSpace(CursorChar: null),
            WordOrder: SettleOrder.Simultaneous,
            Spread: 0f
        );

        string opt1 = "[ New Game ]";
        string opt2 = "[ Continue ]";

        _output.WriteLine($"\"{opt1}\" → \"{opt2}\":");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate(opt1, opt2, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_HeadlineScroll()
    {
        _output.WriteLine("=== Practical: News Headline Transition ===\n");
        _output.WriteLine("Cycling through headlines:\n");

        var space = new WordSpace(
            InnerSpace: new ShuffleSpace(Seed: 42),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.6f
        );

        string headline1 = "BREAKING NEWS TODAY";
        string headline2 = "STOCKS SURGE HIGHER";

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(headline1, headline2, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_CodeRefactor()
    {
        _output.WriteLine("=== Practical: Code Variable Rename ===\n");
        _output.WriteLine("Showing word-by-word code changes:\n");

        var space = new WordSpace(
            InnerSpace: new AsciiSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 0.5f
        );

        string before = "int count = getCount()";
        string after = "var total = getTotal()";

        _output.WriteLine($"Before: {before}");
        _output.WriteLine($"After:  {after}\n");

        for (float p = 0f; p <= 1f; p += 0.125f)
        {
            var result = space.Interpolate(before, after, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Analysis_WordTiming()
    {
        _output.WriteLine("=== Analysis: Word Transition Timing ===\n");
        _output.WriteLine("When does each word start/finish transitioning?\n");

        var space = new WordSpace(
            InnerSpace: new DirectSpace(),
            WordOrder: SettleOrder.Sequential,
            Spread: 1f
        );

        _output.WriteLine("\"A B C D E\" → \"1 2 3 4 5\":\n");

        _output.WriteLine("  Prog | Result      | Notes");
        _output.WriteLine("  ---- | ----------- | -----");

        float[] keyPoints = { 0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f };
        string prev = "";

        foreach (var p in keyPoints)
        {
            var result = space.Interpolate("A B C D E", "1 2 3 4 5", p);
            string changed = result.Text != prev ? "← changed" : "";
            prev = result.Text;
            _output.WriteLine($"  {p:F1}  | \"{result.Text}\" | {changed}");
        }
    }

    [Fact]
    public void Summary_WhenToUseWordSpace()
    {
        _output.WriteLine("=== WHEN TO USE WORD SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Sentence/phrase transitions");
        _output.WriteLine("  • Menu option cycling");
        _output.WriteLine("  • Headline/title animations");
        _output.WriteLine("  • Code diff visualizations");
        _output.WriteLine("  • Multi-word UI labels");
        _output.WriteLine("  • Slot machine style word reveals");
        _output.WriteLine("  • Poetry/lyric transitions");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Single word animations (use inner space directly)");
        _output.WriteLine("  • Character-level effects (use AsciiSpace, etc.)");
        _output.WriteLine("  • When word boundaries shouldn't matter");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • InnerSpace: Space to use for each word's transition");
        _output.WriteLine("  • WordOrder: Sequential, Random, OutsideIn, etc.");
        _output.WriteLine("  • Spread: 0=all together, 1=fully staggered");
        _output.WriteLine("  • WordSeparators: What chars split words (default: space/tab/newline)");
        _output.WriteLine("");
        _output.WriteLine("COMPOSITION:");
        _output.WriteLine("  WordSpace is a 'meta-space' - it orchestrates word transitions");
        _output.WriteLine("  while delegating character animation to the InnerSpace.");
    }

    [Fact]
    public void Feature_DefaultInnerSpace()
    {
        _output.WriteLine("=== Default Inner Space (null) ===\n");
        _output.WriteLine("When InnerSpace is null, uses TextSpaces.Default:\n");

        var space = new WordSpace(
            InnerSpace: null,  // Will use default
            WordOrder: SettleOrder.Sequential,
            Spread: 0.7f
        );

        _output.WriteLine("\"old text\" → \"new text\":");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("old text", "new text", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
}
