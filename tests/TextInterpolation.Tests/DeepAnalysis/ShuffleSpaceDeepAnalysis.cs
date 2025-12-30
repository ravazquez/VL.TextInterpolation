using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of ShuffleSpace behavior.
/// 
/// CONCEPT: ShuffleSpace creates a "slot machine" or "scramble" effect where 
/// characters randomly shuffle through a pool before locking to their final value.
/// 
/// This is useful for:
/// - Slot machine animations
/// - Name reveal effects  
/// - Password/code scrambling
/// - Lottery number displays
/// - Game show reveals
/// 
/// KEY PHASES per character:
/// 1. HOLD - Character shows source value, waiting to activate
/// 2. SHUFFLE - Character cycles through random pool characters
/// 3. LOCK - Character settles to target value
/// </summary>
public class ShuffleSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;
    
    public ShuffleSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Issue_FirstCharacterChangesTooEarly()
    {
        // KNOWN ISSUE: At very small progress values, the first character
        // already starts changing when it should still show the source
        
        var space = new ShuffleSpace(Seed: 42);
        
        _output.WriteLine("=== ISSUE: First Character Changes Too Early ===");
        _output.WriteLine("");
        _output.WriteLine("At very small progress values, characters should still show source:");
        _output.WriteLine("");
        
        var progressValues = new[] { 0f, 0.001f, 0.01f, 0.05f, 0.1f, 0.15f, 0.2f };
        
        foreach (var p in progressValues)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F3}] \"{result.Text}\"");
        }
        
        _output.WriteLine("");
        
        // Check the issue
        var at001 = space.Interpolate("hello", "world", 0.001f);
        bool hasIssue = at001.Text[0] != 'h';
        
        if (hasIssue)
        {
            _output.WriteLine($"⚠ ISSUE CONFIRMED: At p=0.001, first char is '{at001.Text[0]}' (expected 'h')");
            _output.WriteLine("  The first character starts shuffling immediately instead of holding source.");
            _output.WriteLine("  This is because activationTime[0] = 0 for sequential order.");
        }
        else
        {
            _output.WriteLine("✓ Issue appears to be fixed - first character holds source correctly");
        }
    }

    [Fact]
    public void ConceptualBehavior_ThreePhases()
    {
        var space = new ShuffleSpace(Seed: 42, SettleSpread: 1f, ShuffleDuration: 0.3f);
        
        _output.WriteLine("=== Three Phases of Shuffle Animation ===");
        _output.WriteLine("");
        _output.WriteLine("Each character goes through: HOLD → SHUFFLE → LOCK");
        _output.WriteLine("With high spread, characters are staggered:");
        _output.WriteLine("");
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var result = space.Interpolate("ABC", "XYZ", p);
            
            // Show character states
            var states = result.Characters.Select(c => c.State switch
            {
                CharacterState.Source => "HOLD",
                CharacterState.Target => "LOCK",
                _ => "SHUF"
            });
            
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\" ({string.Join("|", states)})");
        }
    }

    [Fact]
    public void VisualEffect_SlotMachine()
    {
        var space = new ShuffleSpace(
            Seed: 123,
            CharacterPool: "0123456789",
            SettleOrder: SettleOrder.Sequential,
            SettleSpread: 0.5f,
            ShuffleDuration: 0.4f
        );
        
        _output.WriteLine("=== Slot Machine Effect ===");
        _output.WriteLine("Numbers spinning and locking left to right:");
        _output.WriteLine("");
        
        // Show more frames for smooth animation visualization
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var result = space.Interpolate("000", "777", p);
            _output.WriteLine($"  [{p:F2}] |{result.Text}|");
        }
    }

    [Fact]
    public void Analysis_SettleOrders()
    {
        _output.WriteLine("=== Comparison of Settle Orders ===");
        _output.WriteLine("How characters lock to final values in different orders:");
        _output.WriteLine("");
        
        var orders = new[] 
        { 
            SettleOrder.Sequential, 
            SettleOrder.ReverseSequential,
            SettleOrder.OutsideIn, 
            SettleOrder.InsideOut,
            SettleOrder.Simultaneous 
        };
        
        foreach (var order in orders)
        {
            var space = new ShuffleSpace(Seed: 42, SettleOrder: order, SettleSpread: 0.8f);
            
            _output.WriteLine($"{order}:");
            for (float p = 0; p <= 1.0f; p += 0.2f)
            {
                var result = space.Interpolate("ABCDE", "12345", p);
                _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Analysis_SpreadParameter()
    {
        _output.WriteLine("=== Effect of Settle Spread Parameter ===");
        _output.WriteLine("Spread controls how staggered the settling is:");
        _output.WriteLine("");
        
        var spreads = new[] { 0f, 0.3f, 0.6f, 1f };
        
        foreach (var spread in spreads)
        {
            var space = new ShuffleSpace(Seed: 42, SettleSpread: spread);
            
            _output.WriteLine($"Spread = {spread:F1}:");
            for (float p = 0.2f; p <= 1.0f; p += 0.2f)
            {
                var result = space.Interpolate("ABCDE", "12345", p);
                _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
        
        _output.WriteLine("Spread=0: All characters settle simultaneously");
        _output.WriteLine("Spread=1: Characters fully staggered across animation");
    }

    [Fact]
    public void Analysis_ShuffleDuration()
    {
        _output.WriteLine("=== Effect of Shuffle Duration Parameter ===");
        _output.WriteLine("Duration controls how long each character shuffles:");
        _output.WriteLine("");
        
        var durations = new[] { 0.1f, 0.3f, 0.5f, 0.7f };
        
        foreach (var dur in durations)
        {
            var space = new ShuffleSpace(Seed: 42, ShuffleDuration: dur, SettleSpread: 0.7f);
            
            _output.WriteLine($"Duration = {dur:F1}:");
            for (float p = 0; p <= 1.0f; p += 0.25f)
            {
                var result = space.Interpolate("ABC", "XYZ", p);
                _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Analysis_CustomCharacterPool()
    {
        _output.WriteLine("=== Custom Character Pool ===");
        _output.WriteLine("Using different pools for different effects:");
        _output.WriteLine("");
        
        // Binary pool
        var binarySpace = new ShuffleSpace(Seed: 42, CharacterPool: "01");
        _output.WriteLine("Binary pool (01):");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var result = binarySpace.Interpolate("AAAA", "TEXT", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        _output.WriteLine("");
        
        // Symbols pool
        var symbolSpace = new ShuffleSpace(Seed: 42, CharacterPool: "@#$%^&*!");
        _output.WriteLine("Symbol pool (@#$%^&*!):");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var result = symbolSpace.Interpolate("AAAA", "TEXT", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        _output.WriteLine("");
        
        // Uppercase letters only
        var upperSpace = new ShuffleSpace(Seed: 42, CharacterPool: "ABCDEFGHIJKLMNOPQRSTUVWXYZ");
        _output.WriteLine("Uppercase letters only:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var result = upperSpace.Interpolate("AAAA", "TEST", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Analysis_Reproducibility()
    {
        _output.WriteLine("=== Seed Reproducibility ===");
        _output.WriteLine("Same seed produces identical results:");
        _output.WriteLine("");
        
        var space1 = new ShuffleSpace(Seed: 12345);
        var space2 = new ShuffleSpace(Seed: 12345);
        var space3 = new ShuffleSpace(Seed: 54321);
        
        _output.WriteLine("Seed 12345 (run 1):");
        for (float p = 0.3f; p <= 0.7f; p += 0.2f)
        {
            var result = space1.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        _output.WriteLine("");
        _output.WriteLine("Seed 12345 (run 2):");
        for (float p = 0.3f; p <= 0.7f; p += 0.2f)
        {
            var result = space2.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        _output.WriteLine("");
        _output.WriteLine("Seed 54321 (different seed):");
        for (float p = 0.3f; p <= 0.7f; p += 0.2f)
        {
            var result = space3.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // Verify reproducibility
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r1 = space1.Interpolate("test", "data", p);
            var r2 = space2.Interpolate("test", "data", p);
            Assert.Equal(r1.Text, r2.Text);
        }
        
        _output.WriteLine("");
        _output.WriteLine("✓ Identical seeds produce identical results");
    }

    [Fact]
    public void PracticalUseCase_NameReveal()
    {
        var space = new ShuffleSpace(
            Seed: 42,
            SettleOrder: SettleOrder.Sequential,
            SettleSpread: 0.6f,
            ShuffleDuration: 0.3f,
            CharacterPool: "ABCDEFGHIJKLMNOPQRSTUVWXYZ"
        );
        
        _output.WriteLine("=== Practical: Award Show Name Reveal ===");
        _output.WriteLine("\"And the winner is...\"");
        _output.WriteLine("");
        
        string hidden = "??????????";
        string winner = "JANE SMITH";
        
        for (float p = 0; p <= 1.0f; p += 0.08f)
        {
            var result = space.Interpolate(hidden, winner, p);
            _output.WriteLine($"  \"{result.Text}\"");
        }
    }

    [Fact]
    public void PracticalUseCase_LotteryNumbers()
    {
        var space = new ShuffleSpace(
            Seed: 777,
            CharacterPool: "0123456789",
            SettleOrder: SettleOrder.Sequential,
            SettleSpread: 0.5f,
            ShuffleDuration: 0.4f
        );
        
        _output.WriteLine("=== Practical: Lottery Number Reveal ===");
        _output.WriteLine("");
        
        string start = "00-00-00";
        string winning = "42-17-33";
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var result = space.Interpolate(start, winning, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void Summary_WhenToUseShuffleSpace()
    {
        _output.WriteLine("=== WHEN TO USE SHUFFLE SPACE ===");
        _output.WriteLine("");
        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Slot machine animations");
        _output.WriteLine("  • Name/winner reveals");
        _output.WriteLine("  • Lottery number displays");
        _output.WriteLine("  • Password scrambling effects");
        _output.WriteLine("  • Game show reveals");
        _output.WriteLine("  • Any 'spinning to reveal' effect");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Clean morphs (use DirectSpace)");
        _output.WriteLine("  • Predictable character transitions (use AsciiSpace)");
        _output.WriteLine("  • Typing effects (use TypewriterSpace)");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • Seed: For reproducible randomness");
        _output.WriteLine("  • CharacterPool: What characters to shuffle through");
        _output.WriteLine("  • SettleOrder: Sequential, Random, OutsideIn, etc.");
        _output.WriteLine("  • SettleSpread: How staggered (0=simultaneous, 1=spread)");
        _output.WriteLine("  • ShuffleDuration: How long each char shuffles");
    }
}
