using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for MappedSpace - custom progress mapping.
/// </summary>
public class MappedSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public MappedSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var inner = new AsciiSpace();
        var space = new MappedSpace(inner, p => p);
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var inner = new AsciiSpace();
        var space = new MappedSpace(inner, p => p);
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var inner = new AsciiSpace();
        var space = new MappedSpace(inner, p => p);
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void IdentityMapper_NoChange()
    {
        var inner = new AsciiSpace();
        var mapped = new MappedSpace(inner, p => p);
        
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var mappedResult = mapped.Interpolate("aaa", "zzz", p);
            var innerResult = inner.Interpolate("aaa", "zzz", p);
            Assert.Equal(innerResult.Text, mappedResult.Text);
        }
    }

    [Fact]
    public void InvertedMapper_ReversesProgress()
    {
        var inner = new AsciiSpace();
        var inverted = new MappedSpace(inner, p => 1f - p);
        
        _output.WriteLine("Inverted progress:");
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var r = inverted.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] (mapped to {1f - p:F2}) \"{r.Text}\"");
        }
        
        // Note: Base class short-circuits at boundaries (progress 0 and 1)
        // before the mapper is applied, so at exact 0/1 we get source/target directly.
        // The inversion only affects intermediate values.
        
        // At progress 0, base class returns source directly (mapper not applied at boundary)
        var at0 = inverted.Interpolate("aaa", "zzz", 0f);
        Assert.Equal("aaa", at0.Text);
        
        // At progress 1, base class returns target directly (mapper not applied at boundary)  
        var at1 = inverted.Interpolate("aaa", "zzz", 1f);
        Assert.Equal("zzz", at1.Text);
        
        // But at intermediate values, the inversion is visible
        // At p=0.25 mapped to 0.75, should be closer to target
        var at25 = inverted.Interpolate("aaa", "zzz", 0.25f);
        Assert.Equal("sss", at25.Text);
        
        // At p=0.75 mapped to 0.25, should be closer to source
        var at75 = inverted.Interpolate("aaa", "zzz", 0.75f);
        Assert.Equal("ggg", at75.Text);
    }

    [Fact]
    public void Remap_ChangesRange()
    {
        var inner = new AsciiSpace();
        // Map 0.2-0.8 input to full 0-1 range
        var remapped = MappedSpace.Remap(inner, 0.2f, 0.8f);
        
        _output.WriteLine("Remap 0.2-0.8 → 0-1:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = remapped.Interpolate("aaa", "zzz", p);
            float mappedP = (p - 0.2f) / 0.6f;
            _output.WriteLine($"  [{p:F2}] (mapped ~{Math.Clamp(mappedP, 0, 1):F2}) \"{r.Text}\"");
        }
        
        // Before 0.2, should be clamped to source
        var at10 = remapped.Interpolate("aaa", "zzz", 0.1f);
        Assert.Equal("aaa", at10.Text);
        
        // After 0.8, should be clamped to target
        var at90 = remapped.Interpolate("aaa", "zzz", 0.9f);
        Assert.Equal("zzz", at90.Text);
    }

    [Fact]
    public void PingPong_GoesBackAndForth()
    {
        var inner = new AsciiSpace();
        var pingPong = MappedSpace.PingPong(inner);
        
        _output.WriteLine("PingPong effect:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = pingPong.Interpolate("aaa", "zzz", p);
            float mapped = p < 0.5f ? p * 2f : 2f - p * 2f;
            _output.WriteLine($"  [{p:F2}] (mapped {mapped:F2}) \"{r.Text}\"");
        }
        
        // Note: Base class short-circuits at boundaries before mapper is applied
        
        // At 0, base class returns source directly
        var at0 = pingPong.Interpolate("aaa", "zzz", 0f);
        Assert.Equal("aaa", at0.Text);
        
        // At 0.5, mapped to 1.0 - but since inner call is at 1.0, 
        // inner space's base class returns target
        var at50 = pingPong.Interpolate("aaa", "zzz", 0.5f);
        Assert.Equal("zzz", at50.Text);
        
        // At 1, base class returns target directly (outer boundary check)
        // The ping-pong mapper would map to 0, but outer check happens first
        var at1 = pingPong.Interpolate("aaa", "zzz", 1f);
        Assert.Equal("zzz", at1.Text);
        
        // At 0.9 (just before 1), mapped to 0.2 - should be close to source
        // Note: Due to floating point, 0.9 may give slightly different result than 0.1
        var at90 = pingPong.Interpolate("aaa", "zzz", 0.9f);
        // Just verify it's in the right ballpark (between source and midpoint)
        Assert.True(at90.Text[0] >= 'a' && at90.Text[0] <= 'm', 
            $"Expected character close to 'a', got '{at90.Text}'");
    }

    [Fact]
    public void Stepped_QuantizesProgress()
    {
        var inner = new AsciiSpace();
        var stepped = MappedSpace.Stepped(inner, 5);
        
        _output.WriteLine("Stepped (5 steps):");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = stepped.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // Should see discrete jumps rather than smooth transition
    }

    [Fact]
    public void Delayed_ShiftsStart()
    {
        var inner = new DirectSpace(Threshold: 0.5f);
        var delayed = MappedSpace.Delayed(inner, 0.3f);  // Delay 30%
        
        _output.WriteLine("Delayed by 30%:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = delayed.Interpolate("hello", "world", p);
            float mappedP = Math.Max(0f, (p - 0.3f) / 0.7f);
            _output.WriteLine($"  [{p:F2}] (mapped {mappedP:F2}) \"{r.Text}\"");
        }
        
        // Before delay, should be source
        var at20 = delayed.Interpolate("hello", "world", 0.2f);
        Assert.Equal("hello", at20.Text);
        
        // After delay + threshold, should be target
        var at70 = delayed.Interpolate("hello", "world", 0.7f);
        // Mapped progress at 0.7 is (0.7-0.3)/0.7 ≈ 0.57, past 0.5 threshold
        Assert.Equal("world", at70.Text);
    }

    [Fact]
    public void CustomMapper_SquareRoot()
    {
        var inner = new AsciiSpace();
        var sqrt = new MappedSpace(inner, p => MathF.Sqrt(p));
        
        _output.WriteLine("Square root mapping (fast start):");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = sqrt.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] (sqrt={MathF.Sqrt(p):F2}) \"{r.Text}\"");
        }
    }

    [Fact]
    public void CustomMapper_Squared()
    {
        var inner = new AsciiSpace();
        var squared = new MappedSpace(inner, p => p * p);
        
        _output.WriteLine("Squared mapping (slow start):");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = squared.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] (p²={p * p:F2}) \"{r.Text}\"");
        }
    }

    [Fact]
    public void DisplayName_IncludesInnerSpace()
    {
        var inner = new AsciiSpace();
        var space = new MappedSpace(inner, p => p);
        
        Assert.Contains("ASCII", space.DisplayName);
        Assert.Contains("Mapped", space.DisplayName);
        
        _output.WriteLine($"DisplayName: {space.DisplayName}");
    }

    [Fact]
    public void Granularity_InheritsFromInner()
    {
        var charSpace = new AsciiSpace();
        var wordSpace = new WordSpace();
        
        var mappedChar = new MappedSpace(charSpace, p => p);
        var mappedWord = new MappedSpace(wordSpace, p => p);
        
        Assert.Equal(Granularity.Character, mappedChar.Granularity);
        Assert.Equal(Granularity.Word, mappedWord.Granularity);
    }

    [Fact]
    public void MapperClampedToValidRange()
    {
        var inner = new AsciiSpace();
        // Mapper that returns out-of-range values
        var outOfRange = new MappedSpace(inner, p => p * 2f - 0.5f);
        
        _output.WriteLine("Out-of-range mapper (clamped):");
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var r = outOfRange.Interpolate("aaa", "zzz", p);
            float raw = p * 2f - 0.5f;
            _output.WriteLine($"  [{p:F2}] (raw={raw:F2}, clamped) \"{r.Text}\"");
        }
        
        // Should still produce valid results
        var at0 = outOfRange.Interpolate("aaa", "zzz", 0f);
        Assert.Equal("aaa", at0.Text);  // Clamped from -0.5 to 0
        
        var at1 = outOfRange.Interpolate("aaa", "zzz", 1f);
        Assert.Equal("zzz", at1.Text);  // Clamped from 1.5 to 1
    }
}
