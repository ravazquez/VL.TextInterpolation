using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for WordLadderSpace - dictionary-based word transitions.
/// </summary>
public class WordLadderSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    // Simple test dictionary
    private static readonly HashSet<string> TestDictionary = new(StringComparer.OrdinalIgnoreCase)
    {
        "cat", "cot", "cog", "dog", "dot", "hat", "hot", "hog",
        "bat", "bag", "big", "bit", "bot", "but",
        "man", "men", "hen", "pen", "pan", "can", "van",
        "top", "tip", "tap", "rap", "sap", "sad", "mad"
    };
    
    public WordLadderSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new WordLadderSpace();
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new WordLadderSpace();
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new WordLadderSpace();
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var space = new WordLadderSpace();
        AssertProgressClamped(space, "hello", "world");
    }

    [Fact]
    public void WithDictionary_FindsWordLadder()
    {
        var space = WordLadderSpace.WithDictionary(TestDictionary);
        
        _output.WriteLine("'cat' → 'dog' with dictionary:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("cat", "dog", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("cat", "dog", 0f);
        var at1 = space.Interpolate("cat", "dog", 1f);
        Assert.Equal("cat", at0.Text);
        Assert.Equal("dog", at1.Text);
    }

    [Fact]
    public void WithDictionary_LongerPath()
    {
        var space = WordLadderSpace.WithDictionary(TestDictionary);
        
        _output.WriteLine("'cat' → 'hat' with dictionary:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("cat", "hat", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void NoDictionary_UsesFallbackInterpolation()
    {
        var space = new WordLadderSpace();
        
        _output.WriteLine("'abc' → 'xyz' without dictionary:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // Should use alphabetic fallback
        var mid = space.Interpolate("abc", "xyz", 0.5f);
        _output.WriteLine($"Midpoint: \"{mid.Text}\"");
        
        // Characters should be between source and target
        Assert.True(mid.Text[0] >= 'a' && mid.Text[0] <= 'x', 
            $"Expected first char between 'a' and 'x', got '{mid.Text[0]}'");
    }

    [Fact]
    public void DifferentLengthWords_UseFallback()
    {
        var space = WordLadderSpace.WithDictionary(TestDictionary);
        
        // Different length words can't have a ladder
        _output.WriteLine("'cat' → 'hello' (different lengths):");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("cat", "hello", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("cat", "hello", 0f);
        var at1 = space.Interpolate("cat", "hello", 1f);
        Assert.Equal("cat", at0.Text);
        Assert.Equal("hello", at1.Text);
    }

    [Fact]
    public void NoPathInDictionary_UsesFallback()
    {
        var space = WordLadderSpace.WithDictionary(TestDictionary);
        
        // xyz and abc are not in dictionary
        _output.WriteLine("'xyz' → 'abc' (not in dictionary):");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("xyz", "abc", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void Granularity_IsWord()
    {
        var space = new WordLadderSpace();
        Assert.Equal(Granularity.Word, space.Granularity);
    }

    [Fact]
    public void MaxSteps_LimitsSearch()
    {
        var space = new WordLadderSpace(TestDictionary, MaxSteps: 2);
        
        _output.WriteLine("'cat' → 'dog' with MaxSteps=2:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("cat", "dog", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void IdenticalStrings_NoChange()
    {
        var space = WordLadderSpace.WithDictionary(TestDictionary);
        
        var at50 = space.Interpolate("cat", "cat", 0.5f);
        Assert.Equal("cat", at50.Text);
    }

    [Fact]
    public void CaseSensitivity_HandledGracefully()
    {
        var space = WordLadderSpace.WithDictionary(TestDictionary);
        
        _output.WriteLine("'CAT' → 'DOG' (uppercase):");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("CAT", "DOG", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at1 = space.Interpolate("CAT", "DOG", 1f);
        Assert.Equal("DOG", at1.Text);
    }

    [Fact]
    public void FallbackInterpolation_ShowsLetterMorphing()
    {
        var space = new WordLadderSpace();
        
        _output.WriteLine("'aaa' → 'zzz' (no dictionary):");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // Should show gradual letter change
        var early = space.Interpolate("aaa", "zzz", 0.2f);
        var late = space.Interpolate("aaa", "zzz", 0.8f);
        
        _output.WriteLine($"At 0.2: \"{early.Text}\"");
        _output.WriteLine($"At 0.8: \"{late.Text}\"");
    }

    [Fact]
    public void SpecialCharacters()
    {
        var space = new WordLadderSpace();
        
        var at0 = space.Interpolate("!@#", "$%^", 0f);
        var at1 = space.Interpolate("!@#", "$%^", 1f);
        
        Assert.Equal("!@#", at0.Text);
        Assert.Equal("$%^", at1.Text);
    }

    [Fact]
    public void StaticWithDictionary_Works()
    {
        var space = WordLadderSpace.WithDictionary(new[] { "one", "two", "three" });
        Assert.NotNull(space);
    }
}
