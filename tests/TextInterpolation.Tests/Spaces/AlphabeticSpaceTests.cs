using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

public class AlphabeticSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public AlphabeticSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }
    
    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new AlphabeticSpace();
        AssertBasicContract(space, "hello", "world");
    }
    
    [Fact]
    public void HandlesNullInputs()
    {
        var space = new AlphabeticSpace();
        AssertHandlesNull(space);
    }
    
    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new AlphabeticSpace();
        AssertHandlesEmpty(space);
    }
    
    [Fact]
    public void IdenticalStringsReturnTarget()
    {
        var space = new AlphabeticSpace();
        AssertIdenticalStrings(space);
    }
    
    [Fact]
    public void ProgressIsClamped()
    {
        var space = new AlphabeticSpace();
        AssertProgressClamped(space, "abc", "xyz");
    }
    
    [Fact]
    public void SimpleAlphabeticTransition()
    {
        var space = new AlphabeticSpace();
        
        // 'a' → 'e' should go through b, c, d
        _output.WriteLine("'a' → 'e' progression:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("a", "e", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
        
        var mid = space.Interpolate("a", "e", 0.5f);
        Assert.Equal("c", mid.Text);
    }
    
    [Fact]
    public void ReverseAlphabeticTransition()
    {
        var space = new AlphabeticSpace();
        
        // 'e' → 'a' should go through d, c, b
        _output.WriteLine("'e' → 'a' progression:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("e", "a", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
        
        var mid = space.Interpolate("e", "a", 0.5f);
        Assert.Equal("c", mid.Text);
    }
    
    [Fact]
    public void PreserveCase_True_KeepsSourceCase()
    {
        var space = new AlphabeticSpace(PreserveCase: true);
        
        var result = space.Interpolate("A", "e", 0.5f);
        _output.WriteLine($"'A' → 'e' at 0.5 (preserve case): '{result.Text}'");
        
        // Should preserve uppercase since source is uppercase
        Assert.True(char.IsUpper(result.Text[0]),
            $"Expected uppercase, got '{result.Text}'");
    }
    
    [Fact]
    public void PreserveCase_False_TransitionsCase()
    {
        var space = new AlphabeticSpace(PreserveCase: false);
        
        _output.WriteLine("'A' → 'e' progression (no case preservation):");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("A", "e", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
        
        // At < 0.5, should be uppercase; at >= 0.5, should be lowercase
        var early = space.Interpolate("A", "e", 0.25f);
        var late = space.Interpolate("A", "e", 0.75f);
        
        Assert.True(char.IsUpper(early.Text[0]), "Early progress should be uppercase");
        Assert.True(char.IsLower(late.Text[0]), "Late progress should be lowercase");
    }
    
    [Fact]
    public void NonLetters_Snap_Behavior()
    {
        var space = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Snap);
        
        _output.WriteLine("'1' → '9' with Snap behavior:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("1", "9", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
        
        // Should snap at 0.5
        var before = space.Interpolate("1", "9", 0.49f);
        var after = space.Interpolate("1", "9", 0.51f);
        
        Assert.Equal("1", before.Text);
        Assert.Equal("9", after.Text);
    }
    
    [Fact]
    public void NonLetters_Hold_Behavior()
    {
        var space = new AlphabeticSpace(NonLetterBehavior: NonLetterBehavior.Hold);
        
        _output.WriteLine("'!' → '?' with Hold behavior:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("!", "?", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
        
        // Should hold source throughout
        var mid = space.Interpolate("!", "?", 0.5f);
        Assert.Equal("!", mid.Text);
    }
    
    [Fact]
    public void MixedLettersAndNonLetters()
    {
        var space = new AlphabeticSpace();
        
        _output.WriteLine("'a1b' → 'z9y' progression:");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("a1b", "z9y", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}'");
        }
        
        // Letters should transition alphabetically, numbers should snap
    }
    
    [Fact]
    public void LetterToNonLetter_Transition()
    {
        var space = new AlphabeticSpace();
        
        _output.WriteLine("'a' → '1' progression:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("a", "1", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
    }
    
    [Fact]
    public void NonLetterToLetter_Transition()
    {
        var space = new AlphabeticSpace();
        
        _output.WriteLine("'!' → 'z' progression:");
        for (float p = 0; p <= 1; p += 0.25f)
        {
            var result = space.Interpolate("!", "z", p);
            _output.WriteLine($"  [{p:F2}] '{result.Text}'");
        }
    }
    
    [Fact]
    public void FullWordTransition()
    {
        var space = new AlphabeticSpace();
        
        _output.WriteLine("'abc' → 'xyz' progression:");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("abc", "xyz", p);
            _output.WriteLine($"  [{p:F1}] '{result.Text}'");
        }
    }
    
    [Fact]
    public void CharacterStates_AreCorrect()
    {
        var space = new AlphabeticSpace();
        var result = space.Interpolate("aa", "zz", 0.5f);
        
        _output.WriteLine("Character states at 0.5:");
        foreach (var ch in result.Characters)
        {
            _output.WriteLine($"  '{ch.Character}' - {ch.State}");
        }
        
        // Mid transition should be marked appropriately
        Assert.All(result.Characters, c => 
            Assert.True(c.State == CharacterState.Intermediate || 
                       c.State == CharacterState.Transitioning));
    }
    
    [Fact]
    public void DifferentLengthStrings()
    {
        var space = new AlphabeticSpace();
        
        var result = space.Interpolate("ab", "xyz", 0.5f);
        _output.WriteLine($"'ab' → 'xyz' at 0.5: '{result.Text}' (length {result.Text.Length})");
        
        Assert.Equal(3, result.Text.Length);
    }
}
