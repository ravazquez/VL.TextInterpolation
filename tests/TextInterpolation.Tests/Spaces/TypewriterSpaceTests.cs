using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for TypewriterSpace - erases source, then types target.
/// </summary>
public class TypewriterSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public TypewriterSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new TypewriterSpace(CursorChar: null);
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new TypewriterSpace();
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new TypewriterSpace();
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var space = new TypewriterSpace(CursorChar: null);
        AssertProgressClamped(space, "hello", "world");
    }

    [Fact]
    public void FirstHalf_ErasesSourceRightToLeft()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        // At progress 0, should show full source
        var at0 = space.Interpolate("hello", "world", 0f);
        Assert.Equal("hello", at0.Text);
        
        // At progress 0.25, should show partial source (about half erased)
        var at25 = space.Interpolate("hello", "world", 0.25f);
        // eraseProgress = 0.25 * 2 = 0.5, so about 2-3 chars remaining
        Assert.True(at25.Text.Length < "hello".Length, $"Expected partial erase, got '{at25.Text}'");
        Assert.StartsWith("h", at25.Text);
        
        // At progress 0.5, should be fully erased (empty)
        var at50 = space.Interpolate("hello", "world", 0.5f);
        Assert.Equal("", at50.Text);
        
        _output.WriteLine("First half erase progression:");
        for (float p = 0; p <= 0.5f; p += 0.1f)
        {
            var r = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void SecondHalf_TypesTargetLeftToRight()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        // At progress 0.5, should be empty (just finished erasing)
        var at50 = space.Interpolate("hello", "world", 0.5f);
        Assert.Equal("", at50.Text);
        
        // At progress 0.75, should show partial target
        var at75 = space.Interpolate("hello", "world", 0.75f);
        // typeProgress = (0.75 - 0.5) * 2 = 0.5, so about 2-3 chars shown
        Assert.True(at75.Text.Length > 0 && at75.Text.Length < "world".Length, 
            $"Expected partial target, got '{at75.Text}'");
        Assert.StartsWith("w", at75.Text);
        
        // At progress 1.0, should show full target
        var at100 = space.Interpolate("hello", "world", 1f);
        Assert.Equal("world", at100.Text);
        
        _output.WriteLine("Second half type progression:");
        for (float p = 0.5f; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void CursorChar_AppearsAtTransitionPoint()
    {
        var space = new TypewriterSpace(CursorChar: '|');
        
        // During erasing phase (progress < 0.5), cursor should appear
        var during = space.Interpolate("hello", "world", 0.25f);
        Assert.Contains("|", during.Text);
        
        _output.WriteLine($"During erase (0.25): \"{during.Text}\"");
        
        // During typing phase (progress > 0.5), cursor should also appear
        var typing = space.Interpolate("hello", "world", 0.75f);
        Assert.Contains("|", typing.Text);
        
        _output.WriteLine($"During type (0.75): \"{typing.Text}\"");
    }

    [Fact]
    public void CursorChar_NullMeansNoCursor()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        var during = space.Interpolate("hello", "world", 0.25f);
        Assert.DoesNotContain("|", during.Text);
        
        _output.WriteLine($"No cursor (0.25): \"{during.Text}\"");
    }

    [Fact]
    public void CustomCursorCharacter()
    {
        var space = new TypewriterSpace(CursorChar: '█');
        
        var result = space.Interpolate("hello", "world", 0.25f);
        Assert.Contains("█", result.Text);
        
        _output.WriteLine($"Custom cursor (0.25): \"{result.Text}\"");
    }

    [Fact]
    public void DifferentLengthStrings_ShortToLong()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        _output.WriteLine("'hi' → 'hello' progression:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("hi", "hello", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\" (len={r.Text.Length})");
        }
        
        var at0 = space.Interpolate("hi", "hello", 0f);
        var at1 = space.Interpolate("hi", "hello", 1f);
        Assert.Equal("hi", at0.Text);
        Assert.Equal("hello", at1.Text);
    }

    [Fact]
    public void DifferentLengthStrings_LongToShort()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        _output.WriteLine("'hello' → 'hi' progression:");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("hello", "hi", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\" (len={r.Text.Length})");
        }
        
        var at0 = space.Interpolate("hello", "hi", 0f);
        var at1 = space.Interpolate("hello", "hi", 1f);
        Assert.Equal("hello", at0.Text);
        Assert.Equal("hi", at1.Text);
    }

    [Fact]
    public void IdenticalStrings()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        _output.WriteLine("'same' → 'same' progression:");
        for (float p = 0; p <= 1.0f; p += 0.25f)
        {
            var r = space.Interpolate("same", "same", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // Identical strings short-circuit - no typewriter effect needed
        var at50 = space.Interpolate("same", "same", 0.5f);
        Assert.Equal("same", at50.Text);
    }

    [Fact]
    public void CharacterStates_FirstHalf_AllSource()
    {
        var space = new TypewriterSpace(CursorChar: null);
        var result = space.Interpolate("hello", "world", 0.25f);
        
        Assert.All(result.Characters, c => Assert.Equal(CharacterState.Source, c.State));
        
        _output.WriteLine($"At 0.25, all {result.Characters.Count()} characters are Source");
    }

    [Fact]
    public void CharacterStates_SecondHalf_AllTarget()
    {
        var space = new TypewriterSpace(CursorChar: null);
        var result = space.Interpolate("hello", "world", 0.75f);
        
        // All visible chars should be target, cursor (if any) would be intermediate
        Assert.True(result.Characters.All(c => 
            c.State == CharacterState.Target || c.State == CharacterState.Intermediate));
        
        _output.WriteLine($"At 0.75, characters: {string.Join(", ", result.Characters.Select(c => c.State))}");
    }

    [Fact]
    public void EmptyToNonEmpty_OnlyTypingPhase()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        _output.WriteLine("'' → 'hello' progression:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("", "hello", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At 0, nothing to erase
        var at0 = space.Interpolate("", "hello", 0f);
        Assert.Equal("", at0.Text);
        
        // At 0.5, still nothing (was never anything to type yet)
        var at50 = space.Interpolate("", "hello", 0.5f);
        Assert.Equal("", at50.Text);
        
        // At 1, full target
        var at1 = space.Interpolate("", "hello", 1f);
        Assert.Equal("hello", at1.Text);
    }

    [Fact]
    public void NonEmptyToEmpty_OnlyErasingPhase()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        _output.WriteLine("'hello' → '' progression:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("hello", "", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("hello", "", 0f);
        Assert.Equal("hello", at0.Text);
        
        var at50 = space.Interpolate("hello", "", 0.5f);
        Assert.Equal("", at50.Text);
        
        var at1 = space.Interpolate("hello", "", 1f);
        Assert.Equal("", at1.Text);
    }

    [Fact]
    public void FullProgression_Visual()
    {
        var space = new TypewriterSpace(CursorChar: '|');
        
        _output.WriteLine("Full typewriter progression 'hello' → 'world':");
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var r = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void SpecialCharacters()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        var at0 = space.Interpolate("!@#", "$%^", 0f);
        var at1 = space.Interpolate("!@#", "$%^", 1f);
        
        Assert.Equal("!@#", at0.Text);
        Assert.Equal("$%^", at1.Text);
    }

    [Fact]
    public void UnicodeCharacters()
    {
        var space = new TypewriterSpace(CursorChar: null);
        
        _output.WriteLine("'日本語' → '中文' progression:");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var r = space.Interpolate("日本語", "中文", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        var at0 = space.Interpolate("日本語", "中文", 0f);
        var at1 = space.Interpolate("日本語", "中文", 1f);
        
        Assert.Equal("日本語", at0.Text);
        Assert.Equal("中文", at1.Text);
    }
}
