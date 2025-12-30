using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of AsciiSpace behavior.
/// 
/// CONCEPT: AsciiSpace creates a "scramble" effect by cycling characters through
/// the ASCII table. This is useful for:
/// - Terminal/hacker-style text reveals
/// - Slot machine spinning effects  
/// - Mysterious decoding animations
/// 
/// The key insight is that characters transition through intermediate ASCII values
/// rather than directly morphing from source to target.
/// </summary>
public class AsciiSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;
    
    public AsciiSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_CharactersCycleThroughAscii()
    {
        // The core concept: when going from 'a' to 'z', we should see
        // intermediate characters like 'b', 'c', 'd', etc. along the way
        var space = new AsciiSpace();
        
        _output.WriteLine("=== ASCII Space Conceptual Analysis ===");
        _output.WriteLine("Going from 'a' to 'z' should cycle through the alphabet:");
        _output.WriteLine("");
        
        var seenChars = new HashSet<char>();
        for (float p = 0; p <= 1.0f; p += 0.04f) // 25 steps
        {
            var result = space.Interpolate("a", "z", p);
            seenChars.Add(result.Text[0]);
            _output.WriteLine($"  [{p:F2}] '{result.Text}' (ASCII {(int)result.Text[0]})");
        }
        
        _output.WriteLine("");
        _output.WriteLine($"Unique characters seen: {seenChars.Count}");
        _output.WriteLine($"Characters: {string.Join(", ", seenChars.OrderBy(c => c))}");
        
        // We should see multiple intermediate characters, not just 'a' and 'z'
        Assert.True(seenChars.Count >= 5, 
            $"Expected to see at least 5 unique characters cycling through, saw only {seenChars.Count}");
    }

    [Fact]
    public void VisualEffect_ScrambleDecoding()
    {
        // This test demonstrates the "decoding" visual effect
        // Like when a computer decodes encrypted text character by character
        var space = new AsciiSpace();
        
        _output.WriteLine("=== Scramble/Decode Effect ===");
        _output.WriteLine("Simulating encrypted text being decoded:");
        _output.WriteLine("");
        
        string encrypted = "KHOOR"; // Simple cipher
        string decrypted = "HELLO";
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var result = space.Interpolate(encrypted, decrypted, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        _output.WriteLine("");
        _output.WriteLine("Notice how each character independently cycles through ASCII values");
    }

    [Fact]
    public void VisualEffect_SlotMachine()
    {
        // Slot machine effect - numbers cycling
        var space = AsciiSpace.Digits;
        
        _output.WriteLine("=== Slot Machine Effect (Digits Only) ===");
        _output.WriteLine("Each digit spins independently:");
        _output.WriteLine("");
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var result = space.Interpolate("000", "777", p);
            _output.WriteLine($"  [{p:F1}] [{result.Text}]");
        }
    }

    [Fact]
    public void Analysis_LinearVsWrapped()
    {
        // Compare linear interpolation vs wrap-around
        var linear = new AsciiSpace(RangeStart: 'A', RangeEnd: 'Z', WrapAround: false);
        var wrapped = new AsciiSpace(RangeStart: 'A', RangeEnd: 'Z', WrapAround: true);
        
        _output.WriteLine("=== Linear vs Wrap-Around Comparison ===");
        _output.WriteLine("Going from 'Z' to 'B' (backwards in alphabet):");
        _output.WriteLine("");
        _output.WriteLine("Linear (goes through middle of alphabet):");
        
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var result = linear.Interpolate("Z", "B", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}'");
        }
        
        _output.WriteLine("");
        _output.WriteLine("Wrapped (goes Z→A→B, shorter path):");
        
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var result = wrapped.Interpolate("Z", "B", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}'");
        }
        
        _output.WriteLine("");
        _output.WriteLine("Use wrap-around for hue-like circular transitions.");
        _output.WriteLine("Use linear for predictable alphabetic transitions.");
    }

    [Fact]
    public void Analysis_FullAsciiRange()
    {
        // Default range spans printable ASCII (space to tilde)
        var space = new AsciiSpace();
        
        _output.WriteLine("=== Full ASCII Range Analysis ===");
        _output.WriteLine($"Default range: '{space.RangeStart}' ({(int)space.RangeStart}) to '{space.RangeEnd}' ({(int)space.RangeEnd})");
        _output.WriteLine("");
        _output.WriteLine("Character 'A' to '!' (going to symbols):");
        
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var result = space.Interpolate("A", "!", p);
            char c = result.Text[0];
            _output.WriteLine($"  [{p:F1}] '{c}' (ASCII {(int)c})");
        }
        
        _output.WriteLine("");
        _output.WriteLine("This shows characters cycling through numbers, symbols, etc.");
    }

    [Fact]
    public void PracticalUseCase_TypewriterWithScramble()
    {
        // A practical combination: typewriter effect with ASCII scramble
        var space = new AsciiSpace();
        
        _output.WriteLine("=== Practical: Matrix-Style Text Reveal ===");
        _output.WriteLine("Like The Matrix - scrambled characters resolving to final text:");
        _output.WriteLine("");
        
        string source = "@#$%^"; // Random symbols
        string target = "HELLO";
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var result = space.Interpolate(source, target, p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void EdgeCase_SameCharacters()
    {
        var space = new AsciiSpace();
        
        _output.WriteLine("=== Edge Case: Identical Characters ===");
        
        // When source == target, no interpolation needed
        var result = space.Interpolate("AAA", "AAA", 0.5f);
        _output.WriteLine($"'AAA' → 'AAA' at 0.5: \"{result.Text}\"");
        
        Assert.Equal("AAA", result.Text);
        _output.WriteLine("✓ Identical strings short-circuit correctly");
    }

    [Fact]
    public void EdgeCase_MixedCaseAndSymbols()
    {
        var space = new AsciiSpace();
        
        _output.WriteLine("=== Edge Case: Mixed Characters ===");
        _output.WriteLine("Lowercase, uppercase, numbers, and symbols:");
        _output.WriteLine("");
        
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var result = space.Interpolate("aA1!", "zZ9?", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void CharacterProgression_IsMonotonic()
    {
        // When going from 'a' to 'z' linearly, ASCII values should increase monotonically
        var space = new AsciiSpace(WrapAround: false);
        
        _output.WriteLine("=== Monotonic Progression Check ===");
        
        int lastAscii = 0;
        bool isMonotonic = true;
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var result = space.Interpolate("a", "z", p);
            int currentAscii = (int)result.Text[0];
            
            if (p > 0 && currentAscii < lastAscii)
            {
                isMonotonic = false;
                _output.WriteLine($"  [{p:F1}] '{result.Text}' ({currentAscii}) - DECREASED from {lastAscii}!");
            }
            else
            {
                _output.WriteLine($"  [{p:F1}] '{result.Text}' ({currentAscii})");
            }
            
            lastAscii = currentAscii;
        }
        
        _output.WriteLine("");
        _output.WriteLine(isMonotonic 
            ? "✓ Progression is monotonically increasing" 
            : "✗ Progression is NOT monotonic (may be intentional with wrap-around)");
        
        Assert.True(isMonotonic, "Linear interpolation should be monotonic");
    }

    [Fact]
    public void Summary_WhenToUseAsciiSpace()
    {
        _output.WriteLine("=== WHEN TO USE ASCII SPACE ===");
        _output.WriteLine("");
        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Terminal/hacker-style text reveals");
        _output.WriteLine("  • Slot machine digit spinning");
        _output.WriteLine("  • Password/code decoding animations");
        _output.WriteLine("  • Mysterious text transformations");
        _output.WriteLine("  • Matrix-style character rain effects");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Clean text morphs (use DirectSpace)");
        _output.WriteLine("  • Word-by-word reveals (use WordSpace)");
        _output.WriteLine("  • Typewriter effects (use TypewriterSpace)");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • RangeStart/RangeEnd: Limit character range (letters, digits, etc.)");
        _output.WriteLine("  • WrapAround: Enable for circular/hue-like transitions");
    }
}
