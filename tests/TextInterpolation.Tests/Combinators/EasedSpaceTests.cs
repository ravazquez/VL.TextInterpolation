using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for EasedSpace - applies easing functions to inner space.
/// </summary>
public class EasedSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public EasedSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var inner = new AsciiSpace();
        var space = new EasedSpace(inner);
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var inner = new AsciiSpace();
        var space = new EasedSpace(inner);
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var inner = new AsciiSpace();
        var space = new EasedSpace(inner);
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var inner = new AsciiSpace();
        var space = new EasedSpace(inner);
        AssertProgressClamped(space, "hello", "world");
    }

    [Fact]
    public void LinearEasing_NoChange()
    {
        var inner = new AsciiSpace();
        var linear = new EasedSpace(inner, EasingType.Linear);
        var noEasing = inner;
        
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var easedResult = linear.Interpolate("aaa", "zzz", p);
            var directResult = noEasing.Interpolate("aaa", "zzz", p);
            Assert.Equal(directResult.Text, easedResult.Text);
        }
    }

    [Fact]
    public void SmoothStep_ChangesProgression()
    {
        var inner = new AsciiSpace();
        var smoothStep = new EasedSpace(inner, EasingType.SmoothStep);
        
        _output.WriteLine("SmoothStep easing 'aaa' → 'zzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = smoothStep.Interpolate("aaa", "zzz", p);
            float easedP = EasedSpace.ApplyEasing(p, EasingType.SmoothStep);
            _output.WriteLine($"  [{p:F2}] (eased: {easedP:F3}) \"{r.Text}\"");
        }
    }

    [Fact]
    public void EaseInQuad_SlowStart()
    {
        var inner = new DirectSpace(Threshold: 0.5f);
        var eased = new EasedSpace(inner, EasingType.EaseInQuad);
        
        // At 0.5 input, eased output is 0.25 (before threshold)
        var at50 = eased.Interpolate("hello", "world", 0.5f);
        Assert.Equal("hello", at50.Text); // Should still be source
        
        // At ~0.71 input, eased output is 0.5 (at threshold)
        var at71 = eased.Interpolate("hello", "world", 0.71f);
        _output.WriteLine($"EaseInQuad at 0.71: \"{at71.Text}\"");
    }

    [Fact]
    public void EaseOutQuad_FastStart()
    {
        var inner = new DirectSpace(Threshold: 0.5f);
        var eased = new EasedSpace(inner, EasingType.EaseOutQuad);
        
        // At 0.3 input, eased output is ~0.51 (past threshold)
        var at30 = eased.Interpolate("hello", "world", 0.3f);
        Assert.Equal("world", at30.Text); // Should already be target
        
        _output.WriteLine($"EaseOutQuad at 0.3: \"{at30.Text}\"");
    }

    [Fact]
    public void AllEasingTypes_ProduceValidResults()
    {
        var inner = new AsciiSpace();
        
        foreach (EasingType easing in Enum.GetValues<EasingType>())
        {
            var space = new EasedSpace(inner, easing);
            
            var at0 = space.Interpolate("hello", "world", 0f);
            var at1 = space.Interpolate("hello", "world", 1f);
            var atMid = space.Interpolate("hello", "world", 0.5f);
            
            Assert.Equal("hello", at0.Text);
            Assert.Equal("world", at1.Text);
            Assert.NotNull(atMid.Text);
            
            _output.WriteLine($"{easing}: at 0.5 = \"{atMid.Text}\"");
        }
    }

    [Fact]
    public void ApplyEasing_ReturnsCorrectValues()
    {
        // Test specific known easing values
        Assert.Equal(0f, EasedSpace.ApplyEasing(0f, EasingType.Linear));
        Assert.Equal(1f, EasedSpace.ApplyEasing(1f, EasingType.Linear));
        Assert.Equal(0.5f, EasedSpace.ApplyEasing(0.5f, EasingType.Linear));
        
        // SmoothStep at 0.5 should be 0.5
        Assert.Equal(0.5f, EasedSpace.ApplyEasing(0.5f, EasingType.SmoothStep), precision: 3);
        
        // EaseInQuad at 0.5 should be 0.25
        Assert.Equal(0.25f, EasedSpace.ApplyEasing(0.5f, EasingType.EaseInQuad), precision: 3);
        
        // EaseOutQuad at 0.5 should be 0.75
        Assert.Equal(0.75f, EasedSpace.ApplyEasing(0.5f, EasingType.EaseOutQuad), precision: 3);
    }

    [Fact]
    public void DisplayName_IncludesInnerSpace()
    {
        var inner = new AsciiSpace();
        var space = new EasedSpace(inner, EasingType.SmoothStep);
        
        Assert.Contains("ASCII", space.DisplayName);
        Assert.Contains("Eased", space.DisplayName);
        
        _output.WriteLine($"DisplayName: {space.DisplayName}");
    }

    [Fact]
    public void Granularity_InheritsFromInner()
    {
        var charSpace = new AsciiSpace();
        var wordSpace = new WordSpace();
        
        var easedChar = new EasedSpace(charSpace);
        var easedWord = new EasedSpace(wordSpace);
        
        Assert.Equal(Granularity.Character, easedChar.Granularity);
        Assert.Equal(Granularity.Word, easedWord.Granularity);
    }

    [Fact]
    public void NestedEasing_Works()
    {
        var inner = new AsciiSpace();
        var eased1 = new EasedSpace(inner, EasingType.EaseInQuad);
        var eased2 = new EasedSpace(eased1, EasingType.EaseOutQuad);
        
        _output.WriteLine("Nested easing (EaseIn + EaseOut) 'aaa' → 'zzz':");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = eased2.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = eased2.Interpolate("aaa", "zzz", 0f);
        var at1 = eased2.Interpolate("aaa", "zzz", 1f);
        Assert.Equal("aaa", at0.Text);
        Assert.Equal("zzz", at1.Text);
    }

    [Fact]
    public void BounceEasing_Visual()
    {
        var inner = new DirectSpace(Threshold: 0.5f);
        var bounce = new EasedSpace(inner, EasingType.EaseOutBounce);
        
        _output.WriteLine("EaseOutBounce with DirectSpace:");
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var easedP = EasedSpace.ApplyEasing(p, EasingType.EaseOutBounce);
            var r = bounce.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] eased={easedP:F3} \"{r.Text}\"");
        }
    }

    [Fact]
    public void ElasticEasing_CanOvershoot()
    {
        // Elastic easing can produce values outside 0-1 range temporarily
        var elasticOut = EasedSpace.ApplyEasing(0.8f, EasingType.EaseOutElastic);
        _output.WriteLine($"EaseOutElastic at 0.8: {elasticOut}");
        
        // Should still work with text interpolation
        var inner = new AsciiSpace();
        var space = new EasedSpace(inner, EasingType.EaseOutElastic);
        
        var result = space.Interpolate("hello", "world", 0.8f);
        Assert.NotNull(result.Text);
        _output.WriteLine($"Result at 0.8: \"{result.Text}\"");
    }

    [Fact]
    public void CompareEasingCurves()
    {
        var inner = new AsciiSpace();
        
        var linear = new EasedSpace(inner, EasingType.Linear);
        var smooth = new EasedSpace(inner, EasingType.SmoothStep);
        var easeIn = new EasedSpace(inner, EasingType.EaseInCubic);
        var easeOut = new EasedSpace(inner, EasingType.EaseOutCubic);
        
        _output.WriteLine("Comparing easing curves 'aaa' → 'zzz':");
        _output.WriteLine("Progress | Linear | Smooth | EaseIn | EaseOut");
        _output.WriteLine("---------|--------|--------|--------|--------");
        
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var rL = linear.Interpolate("aaa", "zzz", p).Text;
            var rS = smooth.Interpolate("aaa", "zzz", p).Text;
            var rI = easeIn.Interpolate("aaa", "zzz", p).Text;
            var rO = easeOut.Interpolate("aaa", "zzz", p).Text;
            
            _output.WriteLine($"  {p:F1}    |  {rL}   |  {rS}   |  {rI}   |  {rO}");
        }
    }
}
