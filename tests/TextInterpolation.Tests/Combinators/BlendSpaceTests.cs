using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for BlendSpace - blends two spaces.
/// </summary>
public class BlendSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public BlendSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new BlendSpace(new AsciiSpace(), new DirectSpace());
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new BlendSpace(new AsciiSpace(), new DirectSpace());
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new BlendSpace(new AsciiSpace(), new DirectSpace());
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void BlendZero_UsesOnlySpaceA()
    {
        var spaceA = new DirectSpace(Threshold: 0.3f);  // Switches early
        var spaceB = new DirectSpace(Threshold: 0.7f);  // Switches late
        var blend = new BlendSpace(spaceA, spaceB, Blend: 0f, BlendMode: SpaceBlendMode.Threshold);
        
        var at50 = blend.Interpolate("hello", "world", 0.5f);
        // With blend=0, should use spaceA which switches at 0.3
        Assert.Equal("world", at50.Text);
        
        _output.WriteLine($"Blend=0 at 0.5: \"{at50.Text}\"");
    }

    [Fact]
    public void BlendOne_UsesOnlySpaceB()
    {
        var spaceA = new DirectSpace(Threshold: 0.3f);
        var spaceB = new DirectSpace(Threshold: 0.7f);
        var blend = new BlendSpace(spaceA, spaceB, Blend: 1f, BlendMode: SpaceBlendMode.Threshold);
        
        var at50 = blend.Interpolate("hello", "world", 0.5f);
        // With blend=1, should use spaceB which hasn't switched yet at 0.5
        Assert.Equal("hello", at50.Text);
        
        _output.WriteLine($"Blend=1 at 0.5: \"{at50.Text}\"");
    }

    [Fact]
    public void BlendMode_Interleave()
    {
        var spaceA = new DirectSpace(Threshold: 0f);  // Always target immediately
        var spaceB = new DirectSpace(Threshold: 1f);  // Always source until 1
        var blend = new BlendSpace(spaceA, spaceB, Blend: 0.5f, BlendMode: SpaceBlendMode.Interleave);
        
        var result = blend.Interpolate("aaaaa", "zzzzz", 0.5f);
        _output.WriteLine($"Interleave blend=0.5: \"{result.Text}\"");
        
        // Should have mix of a's and z's
        Assert.Contains('a', result.Text);
        Assert.Contains('z', result.Text);
    }

    [Fact]
    public void BlendMode_LeftRight()
    {
        var spaceA = new DirectSpace(Threshold: 0f);  // Always z
        var spaceB = new DirectSpace(Threshold: 1f);  // Always a until end
        var blend = new BlendSpace(spaceA, spaceB, Blend: 0.5f, BlendMode: SpaceBlendMode.LeftRight);
        
        _output.WriteLine("LeftRight blend at various blend values:");
        for (float b = 0; b <= 1.0f; b += 0.25f)
        {
            var testBlend = new BlendSpace(spaceA, spaceB, Blend: b, BlendMode: SpaceBlendMode.LeftRight);
            var result = testBlend.Interpolate("aaaaa", "zzzzz", 0.5f);
            _output.WriteLine($"  Blend={b:F2}: \"{result.Text}\"");
        }
    }

    [Fact]
    public void BlendMode_Random()
    {
        var spaceA = new DirectSpace(Threshold: 0f);
        var spaceB = new DirectSpace(Threshold: 1f);
        var blend = new BlendSpace(spaceA, spaceB, Blend: 0.5f, BlendMode: SpaceBlendMode.Random);
        
        var result = blend.Interpolate("aaaaa", "zzzzz", 0.5f);
        _output.WriteLine($"Random blend=0.5: \"{result.Text}\"");
        
        // Should be deterministic (same result each time)
        var result2 = blend.Interpolate("aaaaa", "zzzzz", 0.5f);
        Assert.Equal(result.Text, result2.Text);
    }

    [Fact]
    public void BlendMode_Threshold()
    {
        var spaceA = new AsciiSpace();
        var spaceB = new DirectSpace();
        
        var blendLow = new BlendSpace(spaceA, spaceB, Blend: 0.25f, BlendMode: SpaceBlendMode.Threshold);
        var blendHigh = new BlendSpace(spaceA, spaceB, Blend: 0.75f, BlendMode: SpaceBlendMode.Threshold);
        
        var resultLow = blendLow.Interpolate("aaa", "zzz", 0.5f);
        var resultHigh = blendHigh.Interpolate("aaa", "zzz", 0.5f);
        
        _output.WriteLine($"Threshold blend=0.25 (uses A): \"{resultLow.Text}\"");
        _output.WriteLine($"Threshold blend=0.75 (uses B): \"{resultHigh.Text}\"");
        
        // Low blend uses A (ASCII), high blend uses B (Direct)
        Assert.NotEqual(resultLow.Text, resultHigh.Text);
    }

    [Fact]
    public void DifferentLengthResults()
    {
        var spaceA = new TypewriterSpace(CursorChar: null);  // Length varies
        var spaceB = new DirectSpace();  // Snaps instantly
        var blend = new BlendSpace(spaceA, spaceB, Blend: 0.5f);
        
        _output.WriteLine("Blending Typewriter with Direct:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = blend.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\" (len={r.Text.Length})");
        }
    }

    [Fact]
    public void VisualProgression_BlendModes()
    {
        var spaceA = new FadeSpace(Direction: FadeDirection.LeftToRight);
        var spaceB = new FadeSpace(Direction: FadeDirection.RightToLeft);
        
        foreach (SpaceBlendMode mode in Enum.GetValues<SpaceBlendMode>())
        {
            var blend = new BlendSpace(spaceA, spaceB, Blend: 0.5f, BlendMode: mode);
            _output.WriteLine($"\n{mode}:");
            for (float p = 0; p <= 1.0f; p += 0.25f)
            {
                var r = blend.Interpolate("aaaaa", "zzzzz", p);
                _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
            }
        }
    }
}
