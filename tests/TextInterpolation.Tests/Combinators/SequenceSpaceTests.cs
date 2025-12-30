using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for SequenceSpace - chains multiple spaces.
/// </summary>
public class SequenceSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public SequenceSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = SequenceSpace.Of(new AsciiSpace(), new DirectSpace());
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = SequenceSpace.Of(new AsciiSpace(), new DirectSpace());
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = SequenceSpace.Of(new AsciiSpace(), new DirectSpace());
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void SingleSpace_BehavesLikeInner()
    {
        var inner = new AsciiSpace();
        var sequence = new SequenceSpace(new[] { inner });
        
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var seqResult = sequence.Interpolate("aaa", "zzz", p);
            var innerResult = inner.Interpolate("aaa", "zzz", p);
            Assert.Equal(innerResult.Text, seqResult.Text);
        }
    }

    [Fact]
    public void TwoSpaces_EqualWeight_SplitsAtHalf()
    {
        var first = new DirectSpace(Threshold: 0.5f);
        var second = new DirectSpace(Threshold: 0.5f);
        var sequence = SequenceSpace.Of(first, second);
        
        _output.WriteLine("Two DirectSpaces in sequence:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = sequence.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At 0.25, we're in first half (first space at 50% local progress)
        var at25 = sequence.Interpolate("hello", "world", 0.25f);
        _output.WriteLine($"At 0.25 (first space 50%): \"{at25.Text}\"");
    }

    [Fact]
    public void ThreeSpaces_EqualWeight()
    {
        var spaces = new ITextSpace[]
        {
            new DirectSpace(Threshold: 0.5f),
            new DirectSpace(Threshold: 0.5f),
            new DirectSpace(Threshold: 0.5f)
        };
        var sequence = new SequenceSpace(spaces);
        
        _output.WriteLine("Three DirectSpaces in sequence:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = sequence.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void CustomWeights_UnequalDistribution()
    {
        var spaces = new ITextSpace[]
        {
            new DirectSpace(Threshold: 0.5f),
            new DirectSpace(Threshold: 0.5f)
        };
        // First space gets 25%, second gets 75%
        var weights = new[] { 0.25f, 0.75f };
        var sequence = new SequenceSpace(spaces, weights);
        
        _output.WriteLine("Weighted sequence (25%/75%):");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = sequence.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At 0.125, we're at first space 50% (threshold reached)
        var at125 = sequence.Interpolate("hello", "world", 0.125f);
        _output.WriteLine($"At 0.125 (first space 50%): \"{at125.Text}\"");
    }

    [Fact]
    public void OfHelper_TwoSpaces()
    {
        var sequence = SequenceSpace.Of(new AsciiSpace(), new DirectSpace());
        Assert.Equal(2, ((IReadOnlyList<ITextSpace>)sequence.Spaces).Count);
    }

    [Fact]
    public void OfHelper_ThreeSpaces()
    {
        var sequence = SequenceSpace.Of(
            new AsciiSpace(), 
            new DirectSpace(), 
            new TypewriterSpace()
        );
        Assert.Equal(3, ((IReadOnlyList<ITextSpace>)sequence.Spaces).Count);
    }

    [Fact]
    public void DifferentSpaceTypes_InSequence()
    {
        var sequence = SequenceSpace.Of(
            new TypewriterSpace(CursorChar: null),
            new ShuffleSpace(Seed: 42)
        );
        
        _output.WriteLine("Typewriter then Shuffle:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = sequence.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = sequence.Interpolate("hello", "world", 0f);
        var at1 = sequence.Interpolate("hello", "world", 1f);
        Assert.Equal("hello", at0.Text);
        Assert.Equal("world", at1.Text);
    }

    [Fact]
    public void EmptySpaceList_ReturnsSource()
    {
        var sequence = new SequenceSpace(Array.Empty<ITextSpace>());
        var result = sequence.Interpolate("hello", "world", 0.5f);
        Assert.Equal("hello", result.Text);
    }

    [Fact]
    public void VisualProgression()
    {
        var sequence = SequenceSpace.Of(
            new FadeSpace(Direction: FadeDirection.LeftToRight),
            new FadeSpace(Direction: FadeDirection.RightToLeft)
        );
        
        _output.WriteLine("FadeL2R then FadeR2L:");
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var r = sequence.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }
}
