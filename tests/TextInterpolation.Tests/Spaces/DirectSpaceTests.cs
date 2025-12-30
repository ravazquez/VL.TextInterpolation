using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for DirectSpace - the simplest space that snaps at a threshold.
/// </summary>
public class DirectSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public DirectSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new DirectSpace();
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new DirectSpace();
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new DirectSpace();
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var space = new DirectSpace();
        AssertProgressClamped(space, "hello", "world");
    }

    [Fact]
    public void DefaultThreshold_IsHalf()
    {
        var space = new DirectSpace();
        
        // Below threshold should return source
        var below = space.Interpolate("hello", "world", 0.49f);
        Assert.Equal("hello", below.Text);
        
        // At/above threshold should return target
        var at = space.Interpolate("hello", "world", 0.5f);
        Assert.Equal("world", at.Text);
        
        var above = space.Interpolate("hello", "world", 0.51f);
        Assert.Equal("world", above.Text);
        
        _output.WriteLine($"At 0.49: '{below.Text}'");
        _output.WriteLine($"At 0.50: '{at.Text}'");
        _output.WriteLine($"At 0.51: '{above.Text}'");
    }

    [Fact]
    public void CustomThreshold_Zero_AlwaysTarget()
    {
        var space = new DirectSpace(Threshold: 0f);
        
        // Even at tiny progress > 0, should return target (threshold is 0)
        // Note: at exactly 0, base class returns source
        var atTiny = space.Interpolate("hello", "world", 0.001f);
        Assert.Equal("world", atTiny.Text);
        
        var atHalf = space.Interpolate("hello", "world", 0.5f);
        Assert.Equal("world", atHalf.Text);
        
        _output.WriteLine($"Threshold 0: At progress 0.001 → '{atTiny.Text}'");
    }

    [Fact]
    public void CustomThreshold_One_AlwaysSource()
    {
        var space = new DirectSpace(Threshold: 1f);
        
        // Below 1 should be source
        var atHalf = space.Interpolate("hello", "world", 0.5f);
        Assert.Equal("hello", atHalf.Text);
        
        var atNearOne = space.Interpolate("hello", "world", 0.99f);
        Assert.Equal("hello", atNearOne.Text);
        
        // At exactly 1 should be target (base class handles this)
        var atOne = space.Interpolate("hello", "world", 1f);
        Assert.Equal("world", atOne.Text);
        
        _output.WriteLine($"Threshold 1: At progress 0.5 → '{atHalf.Text}'");
        _output.WriteLine($"Threshold 1: At progress 0.99 → '{atNearOne.Text}'");
        _output.WriteLine($"Threshold 1: At progress 1.0 → '{atOne.Text}'");
    }

    [Fact]
    public void CustomThreshold_Quarter()
    {
        var space = new DirectSpace(Threshold: 0.25f);
        
        var at20 = space.Interpolate("hello", "world", 0.20f);
        var at25 = space.Interpolate("hello", "world", 0.25f);
        var at30 = space.Interpolate("hello", "world", 0.30f);
        
        Assert.Equal("hello", at20.Text);
        Assert.Equal("world", at25.Text);
        Assert.Equal("world", at30.Text);
        
        _output.WriteLine($"Threshold 0.25: At 0.20 → '{at20.Text}'");
        _output.WriteLine($"Threshold 0.25: At 0.25 → '{at25.Text}'");
        _output.WriteLine($"Threshold 0.25: At 0.30 → '{at30.Text}'");
    }

    [Fact]
    public void DifferentLengthStrings()
    {
        var space = new DirectSpace();
        
        var shortToLong = space.Interpolate("hi", "hello", 0.49f);
        Assert.Equal("hi", shortToLong.Text);
        
        var shortToLongAfter = space.Interpolate("hi", "hello", 0.5f);
        Assert.Equal("hello", shortToLongAfter.Text);
        
        _output.WriteLine($"'hi' → 'hello' at 0.49: '{shortToLong.Text}'");
        _output.WriteLine($"'hi' → 'hello' at 0.50: '{shortToLongAfter.Text}'");
    }

    [Fact]
    public void IdenticalStrings_AlwaysReturnSame()
    {
        var space = new DirectSpace();
        
        var atZero = space.Interpolate("same", "same", 0f);
        var atHalf = space.Interpolate("same", "same", 0.5f);
        var atOne = space.Interpolate("same", "same", 1f);
        
        Assert.Equal("same", atZero.Text);
        Assert.Equal("same", atHalf.Text);
        Assert.Equal("same", atOne.Text);
    }

    [Fact]
    public void CharacterStates_AllSource_BeforeThreshold()
    {
        var space = new DirectSpace(Threshold: 0.5f);
        var result = space.Interpolate("abc", "xyz", 0.25f);
        
        Assert.All(result.Characters, c => Assert.Equal(CharacterState.Source, c.State));
        _output.WriteLine($"At 0.25, all characters are: {result.Characters[0].State}");
    }

    [Fact]
    public void CharacterStates_AllTarget_AfterThreshold()
    {
        var space = new DirectSpace(Threshold: 0.5f);
        var result = space.Interpolate("abc", "xyz", 0.75f);
        
        Assert.All(result.Characters, c => Assert.Equal(CharacterState.Target, c.State));
        _output.WriteLine($"At 0.75, all characters are: {result.Characters[0].State}");
    }

    [Fact]
    public void EmptyToNonEmpty_Transition()
    {
        var space = new DirectSpace();
        
        var before = space.Interpolate("", "hello", 0.49f);
        var after = space.Interpolate("", "hello", 0.5f);
        
        Assert.Equal("", before.Text);
        Assert.Equal("hello", after.Text);
        
        _output.WriteLine($"'' → 'hello' at 0.49: '{before.Text}'");
        _output.WriteLine($"'' → 'hello' at 0.50: '{after.Text}'");
    }

    [Fact]
    public void NonEmptyToEmpty_Transition()
    {
        var space = new DirectSpace();
        
        var before = space.Interpolate("hello", "", 0.49f);
        var after = space.Interpolate("hello", "", 0.5f);
        
        Assert.Equal("hello", before.Text);
        Assert.Equal("", after.Text);
        
        _output.WriteLine($"'hello' → '' at 0.49: '{before.Text}'");
        _output.WriteLine($"'hello' → '' at 0.50: '{after.Text}'");
    }

    [Fact]
    public void SpecialCharacters()
    {
        var space = new DirectSpace();
        
        var result1 = space.Interpolate("!@#", "$%^", 0.49f);
        var result2 = space.Interpolate("!@#", "$%^", 0.5f);
        
        Assert.Equal("!@#", result1.Text);
        Assert.Equal("$%^", result2.Text);
    }

    [Fact]
    public void UnicodeCharacters()
    {
        var space = new DirectSpace();
        
        var result1 = space.Interpolate("日本語", "中文", 0.49f);
        var result2 = space.Interpolate("日本語", "中文", 0.5f);
        
        Assert.Equal("日本語", result1.Text);
        Assert.Equal("中文", result2.Text);
        
        _output.WriteLine($"'日本語' → '中文' at 0.49: '{result1.Text}'");
        _output.WriteLine($"'日本語' → '中文' at 0.50: '{result2.Text}'");
    }
    
    [Fact]
    public void StaticHelpers_Immediate()
    {
        var space = DirectSpace.Immediate;
        Assert.Equal(0f, space.Threshold);
        
        var result = space.Interpolate("hello", "world", 0.001f);
        Assert.Equal("world", result.Text);
    }
    
    [Fact]
    public void StaticHelpers_AtEnd()
    {
        var space = DirectSpace.AtEnd;
        Assert.Equal(1f, space.Threshold);
        
        var result = space.Interpolate("hello", "world", 0.99f);
        Assert.Equal("hello", result.Text);
    }
}
