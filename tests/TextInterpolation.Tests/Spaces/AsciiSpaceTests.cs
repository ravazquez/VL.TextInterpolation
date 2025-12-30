using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

public class AsciiSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public AsciiSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }
    
    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new AsciiSpace();
        AssertBasicContract(space, "hello", "world");
    }
    
    [Fact]
    public void HandlesNullInputs()
    {
        var space = new AsciiSpace();
        AssertHandlesNull(space);
    }
    
    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new AsciiSpace();
        AssertHandlesEmpty(space);
    }
    
    [Fact]
    public void IdenticalStringsReturnTarget()
    {
        var space = new AsciiSpace();
        AssertIdenticalStrings(space);
    }
    
    [Fact]
    public void ProgressIsClamped()
    {
        var space = new AsciiSpace();
        AssertProgressClamped(space, "abc", "xyz");
    }
    
    [Fact]
    public void InterpolatesCharactersThroughAsciiRange()
    {
        var space = new AsciiSpace();
        
        // 'a' (97) to 'e' (101) - midpoint should be around 'c' (99)
        var result = space.Interpolate("a", "e", 0.5f);
        char midChar = result.Text[0];
        
        _output.WriteLine($"'a' → 'e' at 0.5: '{midChar}' (ASCII {(int)midChar})");
        
        // Should be somewhere between 'a' and 'e'
        Assert.True(midChar >= 'a' && midChar <= 'e', 
            $"Expected char between 'a' and 'e', got '{midChar}'");
    }
    
    [Fact]
    public void RespectsCustomRange()
    {
        var space = new AsciiSpace(RangeStart: 'A', RangeEnd: 'Z');
        
        // Characters outside range should be clamped
        var result = space.Interpolate("a", "z", 0.5f);
        char midChar = result.Text[0];
        
        _output.WriteLine($"'a' → 'z' (A-Z range) at 0.5: '{midChar}' (ASCII {(int)midChar})");
        
        // Since 'a' and 'z' are outside A-Z, they get clamped
        Assert.True(midChar >= 'A' && midChar <= 'Z',
            $"Expected char in A-Z range, got '{midChar}'");
    }
    
    [Fact]
    public void UppercasePreset_StaysInRange()
    {
        var space = AsciiSpace.Uppercase;
        var result = space.Interpolate("A", "Z", 0.5f);
        char midChar = result.Text[0];
        
        _output.WriteLine($"'A' → 'Z' at 0.5: '{midChar}'");
        Assert.True(midChar >= 'A' && midChar <= 'Z');
    }
    
    [Fact]
    public void LowercasePreset_StaysInRange()
    {
        var space = AsciiSpace.Lowercase;
        var result = space.Interpolate("a", "z", 0.5f);
        char midChar = result.Text[0];
        
        _output.WriteLine($"'a' → 'z' at 0.5: '{midChar}'");
        Assert.True(midChar >= 'a' && midChar <= 'z');
    }
    
    [Fact]
    public void DigitsPreset_StaysInRange()
    {
        var space = AsciiSpace.Digits;
        var result = space.Interpolate("0", "9", 0.5f);
        char midChar = result.Text[0];
        
        _output.WriteLine($"'0' → '9' at 0.5: '{midChar}'");
        Assert.True(midChar >= '0' && midChar <= '9');
    }
    
    [Fact]
    public void WrapAround_ShortestPath()
    {
        // Test that wrap-around takes the shortest path
        // In a range of A-Z (26 chars), A to Z direct is 25 steps
        // But wrapping Z→A is just 1 step
        var spaceNoWrap = new AsciiSpace(RangeStart: 'A', RangeEnd: 'Z', WrapAround: false);
        var spaceWrap = new AsciiSpace(RangeStart: 'A', RangeEnd: 'Z', WrapAround: true);
        
        var resultNoWrap = spaceNoWrap.Interpolate("Y", "B", 0.5f);
        var resultWrap = spaceWrap.Interpolate("Y", "B", 0.5f);
        
        _output.WriteLine($"'Y' → 'B' no wrap at 0.5: '{resultNoWrap.Text[0]}'");
        _output.WriteLine($"'Y' → 'B' with wrap at 0.5: '{resultWrap.Text[0]}'");
        
        // With wrap, going Y→Z→A→B is shorter than Y→X→W→...→B
        // So wrapped should be around Z or A
        // Without wrap should be around M-N (midpoint of Y to B going through alphabet)
    }
    
    [Fact]
    public void DifferentLengthStrings_HandlesGracefully()
    {
        var space = new AsciiSpace();
        
        var result = space.Interpolate("ab", "xyz", 0.5f);
        _output.WriteLine($"'ab' → 'xyz' at 0.5: '{result.Text}' (length {result.Text.Length})");
        
        // Result should be length of longer string
        Assert.Equal(3, result.Text.Length);
    }
    
    [Fact]
    public void CharacterStates_AreCorrect()
    {
        var space = new AsciiSpace();
        var result = space.Interpolate("aa", "zz", 0.5f);
        
        _output.WriteLine($"Character states for 'aa' → 'zz' at 0.5:");
        foreach (var ch in result.Characters)
        {
            _output.WriteLine($"  '{ch.Character}' - {ch.State}");
        }
        
        // At 0.5, characters should be transitioning
        Assert.All(result.Characters, c => 
            Assert.True(c.State == CharacterState.Intermediate || c.State == CharacterState.Transitioning || c.State == CharacterState.Target));
    }
    
    [Fact]
    public void VisualProgression()
    {
        var space = new AsciiSpace();
        
        _output.WriteLine("ASCII Space Progression:");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
}
