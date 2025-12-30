using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for WordSpace - word-level interpolation.
/// </summary>
public class WordSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public WordSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new WordSpace();
        AssertBasicContract(space, "hello world", "foo bar");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new WordSpace();
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new WordSpace();
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var space = new WordSpace();
        AssertProgressClamped(space, "hello world", "foo bar");
    }

    [Fact]
    public void SingleWord_TransitionsLikeCharSpace()
    {
        var space = new WordSpace();
        
        _output.WriteLine("Single word 'hello' → 'world':");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("hello", "world", 0f);
        var at1 = space.Interpolate("hello", "world", 1f);
        Assert.Equal("hello", at0.Text);
        Assert.Equal("world", at1.Text);
    }

    [Fact]
    public void MultipleWords_TransitionSequentially()
    {
        var space = new WordSpace(WordOrder: SettleOrder.Sequential, Spread: 0.8f);
        
        _output.WriteLine("Sequential word transition 'one two three' → 'foo bar baz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("one two three", "foo bar baz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("one two three", "foo bar baz", 0f);
        var at1 = space.Interpolate("one two three", "foo bar baz", 1f);
        Assert.Equal("one two three", at0.Text);
        Assert.Equal("foo bar baz", at1.Text);
    }

    [Fact]
    public void WordOrder_ReverseSequential()
    {
        var space = new WordSpace(WordOrder: SettleOrder.ReverseSequential, Spread: 0.8f);
        
        _output.WriteLine("Reverse sequential 'one two three' → 'foo bar baz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("one two three", "foo bar baz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void WordOrder_Simultaneous()
    {
        var space = new WordSpace(WordOrder: SettleOrder.Simultaneous, Spread: 0f);
        
        _output.WriteLine("Simultaneous 'one two three' → 'foo bar baz':");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("one two three", "foo bar baz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void DifferentWordCount_ShortToLong()
    {
        var space = new WordSpace();
        
        _output.WriteLine("'a b' → 'x y z' word transition:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("a b", "x y z", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("a b", "x y z", 0f);
        var at1 = space.Interpolate("a b", "x y z", 1f);
        Assert.Equal("a b", at0.Text);
        Assert.Equal("x y z", at1.Text);
    }

    [Fact]
    public void DifferentWordCount_LongToShort()
    {
        var space = new WordSpace();
        
        _output.WriteLine("'x y z' → 'a b' word transition:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("x y z", "a b", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("x y z", "a b", 0f);
        var at1 = space.Interpolate("x y z", "a b", 1f);
        Assert.Equal("x y z", at0.Text);
        Assert.Equal("a b", at1.Text);
    }

    [Fact]
    public void Spread_ZeroMeansSimultaneous()
    {
        var space = new WordSpace(Spread: 0f);
        
        _output.WriteLine("Spread=0 'one two three' → 'foo bar baz':");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("one two three", "foo bar baz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void Spread_OneMeansFullyStaggered()
    {
        var space = new WordSpace(Spread: 1f);
        
        _output.WriteLine("Spread=1 'one two three' → 'foo bar baz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("one two three", "foo bar baz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void InnerSpace_CustomTransition()
    {
        var innerSpace = new DirectSpace(Threshold: 0.5f);
        var space = new WordSpace(InnerSpace: innerSpace);
        
        _output.WriteLine("With DirectSpace inner 'hello world' → 'foo bar':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("hello world", "foo bar", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void Granularity_IsWord()
    {
        var space = new WordSpace();
        Assert.Equal(Granularity.Word, space.Granularity);
    }

    [Fact]
    public void IdenticalStrings_NoChange()
    {
        var space = new WordSpace();
        
        var at50 = space.Interpolate("hello world", "hello world", 0.5f);
        Assert.Equal("hello world", at50.Text);
    }

    [Fact]
    public void FullProgression_Visual()
    {
        var space = new WordSpace(WordOrder: SettleOrder.Sequential, Spread: 0.7f);
        
        _output.WriteLine("Full word progression 'The quick brown' → 'A slow green':");
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var r = space.Interpolate("The quick brown", "A slow green", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }
}
