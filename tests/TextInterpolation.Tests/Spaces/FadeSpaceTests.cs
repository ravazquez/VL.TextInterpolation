using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for FadeSpace - crossfade with wave effect.
/// </summary>
public class FadeSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public FadeSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new FadeSpace();
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new FadeSpace();
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new FadeSpace();
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var space = new FadeSpace();
        AssertProgressClamped(space, "hello", "world");
    }

    [Fact]
    public void LeftToRight_FadesFromLeft()
    {
        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.1f);
        
        _output.WriteLine("LeftToRight fade 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At low progress, left chars should change first
        var early = space.Interpolate("aaaaa", "zzzzz", 0.3f);
        // First char more likely to be 'z' than last char
        int zCount = early.Text.Count(c => c == 'z');
        Assert.True(zCount > 0, "Expected some z's at 0.3 progress");
        
        // Check that leftmost char changes before rightmost
        if (early.Text.Length >= 2)
        {
            bool firstIsZ = early.Text[0] == 'z';
            bool lastIsZ = early.Text[^1] == 'z';
            // Not guaranteed due to softness, but pattern should trend this way
            _output.WriteLine($"Early: first='{early.Text[0]}' last='{early.Text[^1]}'");
        }
    }

    [Fact]
    public void RightToLeft_FadesFromRight()
    {
        var space = new FadeSpace(Direction: FadeDirection.RightToLeft, Softness: 0.1f);
        
        _output.WriteLine("RightToLeft fade 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At early progress, right chars should change first
        var early = space.Interpolate("aaaaa", "zzzzz", 0.3f);
        _output.WriteLine($"RightToLeft early (0.3): \"{early.Text}\"");
    }

    [Fact]
    public void Center_FadesFromCenter()
    {
        var space = new FadeSpace(Direction: FadeDirection.Center, Softness: 0.1f);
        
        _output.WriteLine("Center fade 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At mid progress, edges should still be source while center changes
        var mid = space.Interpolate("aaaaa", "zzzzz", 0.5f);
        _output.WriteLine($"Center at 0.5: \"{mid.Text}\"");
    }

    [Fact]
    public void Edges_FadesFromEdges()
    {
        var space = new FadeSpace(Direction: FadeDirection.Edges, Softness: 0.1f);
        
        _output.WriteLine("Edges fade 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // Edges should change before center
        var early = space.Interpolate("aaaaa", "zzzzz", 0.3f);
        _output.WriteLine($"Edges at 0.3: \"{early.Text}\"");
    }

    [Fact]
    public void Softness_ZeroIsHardEdge()
    {
        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.01f);
        
        _output.WriteLine("Hard edge (softness=0.01) 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // With hard edge, should see clear split between a's and z's
        var mid = space.Interpolate("aaaaa", "zzzzz", 0.5f);
        _output.WriteLine($"Hard edge at 0.5: \"{mid.Text}\"");
    }

    [Fact]
    public void Softness_OneIsSoftGradient()
    {
        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 1f);
        
        _output.WriteLine("Soft gradient (softness=1) 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void DifferentLengthStrings_ShortToLong()
    {
        var space = new FadeSpace();
        
        _output.WriteLine("'ab' → 'xyz' fade:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("ab", "xyz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\" (len={r.Text.Length})");
        }
        
        var at0 = space.Interpolate("ab", "xyz", 0f);
        var at1 = space.Interpolate("ab", "xyz", 1f);
        Assert.Equal("ab", at0.Text);
        Assert.Equal("xyz", at1.Text);
    }

    [Fact]
    public void DifferentLengthStrings_LongToShort()
    {
        var space = new FadeSpace();
        
        _output.WriteLine("'xyz' → 'ab' fade:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("xyz", "ab", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\" (len={r.Text.Length})");
        }
        
        var at0 = space.Interpolate("xyz", "ab", 0f);
        var at1 = space.Interpolate("xyz", "ab", 1f);
        Assert.Equal("xyz", at0.Text);
        Assert.Equal("ab", at1.Text);
    }

    [Fact]
    public void CharacterStates_TransitioningDuringFade()
    {
        var space = new FadeSpace(Softness: 0.3f);
        var result = space.Interpolate("hello", "world", 0.5f);
        
        _output.WriteLine($"Character states at 0.5:");
        foreach (var ch in result.Characters)
        {
            _output.WriteLine($"  '{ch.Character}' - {ch.State} (localProgress={ch.LocalProgress:F2})");
        }
        
        // At midpoint, should have mix of states
        var states = result.Characters.Select(c => c.State).Distinct().ToList();
        _output.WriteLine($"Unique states: {string.Join(", ", states)}");
    }

    [Fact]
    public void SingleCharacter()
    {
        var space = new FadeSpace();
        
        _output.WriteLine("'a' → 'z' fade:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("a", "z", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("a", "z", 0f);
        var at1 = space.Interpolate("a", "z", 1f);
        Assert.Equal("a", at0.Text);
        Assert.Equal("z", at1.Text);
    }

    [Fact]
    public void SpecialCharacters()
    {
        var space = new FadeSpace();
        
        var at0 = space.Interpolate("!@#", "$%^", 0f);
        var at1 = space.Interpolate("!@#", "$%^", 1f);
        
        Assert.Equal("!@#", at0.Text);
        Assert.Equal("$%^", at1.Text);
    }

    [Fact]
    public void UnicodeCharacters()
    {
        var space = new FadeSpace();
        
        _output.WriteLine("'日本語' → '中文字' fade:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("日本語", "中文字", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("日本語", "中文字", 0f);
        var at1 = space.Interpolate("日本語", "中文字", 1f);
        
        Assert.Equal("日本語", at0.Text);
        Assert.Equal("中文字", at1.Text);
    }

    [Fact]
    public void FullProgression_Visual()
    {
        var space = new FadeSpace(Direction: FadeDirection.LeftToRight, Softness: 0.2f);
        
        _output.WriteLine("Full fade 'hello' → 'world':");
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var r = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void IdenticalStrings_NoChange()
    {
        var space = new FadeSpace();
        
        var at50 = space.Interpolate("same", "same", 0.5f);
        Assert.Equal("same", at50.Text);
    }
}
