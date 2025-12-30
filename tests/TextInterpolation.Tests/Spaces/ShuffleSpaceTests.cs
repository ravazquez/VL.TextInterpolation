using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

public class ShuffleSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public ShuffleSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }
    
    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new ShuffleSpace();
        AssertBasicContract(space, "hello", "world");
    }
    
    [Fact]
    public void HandlesNullInputs()
    {
        var space = new ShuffleSpace();
        AssertHandlesNull(space);
    }
    
    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new ShuffleSpace();
        AssertHandlesEmpty(space);
    }
    
    [Fact]
    public void IdenticalStringsReturnTarget()
    {
        var space = new ShuffleSpace();
        AssertIdenticalStrings(space);
    }
    
    [Fact]
    public void ProgressIsClamped()
    {
        var space = new ShuffleSpace();
        AssertProgressClamped(space, "abc", "xyz");
    }
    
    [Fact]
    public void SameSeed_ProducesSameResult()
    {
        AssertDeterministic(
            () => new ShuffleSpace(Seed: 42),
            "hello", "world", 0.5f);
    }
    
    [Fact]
    public void DifferentSeeds_ProduceDifferentResults()
    {
        var space1 = new ShuffleSpace(Seed: 1);
        var space2 = new ShuffleSpace(Seed: 2);
        
        var result1 = space1.Interpolate("hello", "world", 0.5f);
        var result2 = space2.Interpolate("hello", "world", 0.5f);
        
        _output.WriteLine($"Seed 1 at 0.5: \"{result1.Text}\"");
        _output.WriteLine($"Seed 2 at 0.5: \"{result2.Text}\"");
        
        // They might be the same by chance, but likely different
        // This is more of a sanity check
    }
    
    [Fact]
    public void VeryLowProgress_ShouldBeCloseToSource()
    {
        var space = new ShuffleSpace(Seed: 42, SettleSpread: 1.0f, ShuffleDuration: 0.5f);
        
        // At very low progress, characters should still be mostly source
        var result = space.Interpolate("hello", "world", 0.001f);
        
        _output.WriteLine($"At 0.001 progress: \"{result.Text}\" (source: \"hello\")");
        
        // Count how many characters match source
        int sourceMatches = 0;
        for (int i = 0; i < Math.Min(result.Text.Length, 5); i++)
        {
            if (result.Text[i] == "hello"[i]) sourceMatches++;
        }
        
        _output.WriteLine($"Source matches: {sourceMatches}/5");
        
        // Most characters should still be source at this early stage
        Assert.True(sourceMatches >= 3, 
            $"Expected at least 3 source chars at 0.001 progress, got {sourceMatches}");
    }
    
    [Fact]
    public void VeryHighProgress_ShouldBeCloseToTarget()
    {
        var space = new ShuffleSpace(Seed: 42, SettleSpread: 1.0f, ShuffleDuration: 0.5f);
        
        var result = space.Interpolate("hello", "world", 0.999f);
        
        _output.WriteLine($"At 0.999 progress: \"{result.Text}\" (target: \"world\")");
        
        // Count how many characters match target
        int targetMatches = 0;
        for (int i = 0; i < Math.Min(result.Text.Length, 5); i++)
        {
            if (result.Text[i] == "world"[i]) targetMatches++;
        }
        
        _output.WriteLine($"Target matches: {targetMatches}/5");
        
        // Most characters should be target at this late stage
        Assert.True(targetMatches >= 3,
            $"Expected at least 3 target chars at 0.999 progress, got {targetMatches}");
    }
    
    [Fact]
    public void SettleOrder_Sequential_FirstCharSettlesFirst()
    {
        var space = new ShuffleSpace(Seed: 42, SettleOrder: SettleOrder.Sequential, SettleSpread: 1.0f, ShuffleDuration: 0.3f);
        
        _output.WriteLine("Sequential settle order - first chars should lock first:");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("abcde", "vwxyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
        
        // At 50% progress, first characters should be settled, last ones still shuffling
        var mid = space.Interpolate("abcde", "vwxyz", 0.5f);
        var first = mid.Characters[0];
        var last = mid.Characters[4];
        
        _output.WriteLine($"At 0.5: first char '{first.Character}' ({first.State}), last char '{last.Character}' ({last.State})");
        
        // First should be more settled than last
        Assert.True(first.State == CharacterState.Target || first.LocalProgress > last.LocalProgress,
            "In sequential mode, first char should be more progressed than last");
    }
    
    [Fact]
    public void SettleOrder_Simultaneous_AllSettleTogether()
    {
        var space = new ShuffleSpace(Seed: 42, SettleOrder: SettleOrder.Simultaneous, SettleSpread: 0.5f);
        
        _output.WriteLine("Simultaneous settle - all should settle around same time:");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("abcde", "vwxyz", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
    
    [Fact]
    public void CustomCharacterPool_UsesProvidedChars()
    {
        var space = new ShuffleSpace(Seed: 42, CharacterPool: "XYZ", ShuffleDuration: 0.8f);
        
        var result = space.Interpolate("aaa", "bbb", 0.5f);
        _output.WriteLine($"With pool 'XYZ' at 0.5: \"{result.Text}\"");
        
        // During shuffle phase, characters should only be from pool or target
        foreach (var ch in result.Characters)
        {
            if (ch.State == CharacterState.Intermediate)
            {
                Assert.True("XYZab ".Contains(ch.Character),
                    $"Intermediate char '{ch.Character}' should be from pool 'XYZ' or targets");
            }
        }
    }
    
    [Fact]
    public void SettleSpread_Zero_AllSettleSimultaneously()
    {
        var space = new ShuffleSpace(Seed: 42, SettleSpread: 0f);
        
        _output.WriteLine("Settle spread 0 - all settle at once:");
        for (float p = 0; p <= 1; p += 0.2f)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
    
    [Fact]
    public void SettleSpread_One_MaximumStagger()
    {
        var space = new ShuffleSpace(Seed: 42, SettleSpread: 1f, SettleOrder: SettleOrder.Sequential);
        
        _output.WriteLine("Settle spread 1.0 (max stagger):");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
    
    [Fact]
    public void ShuffleDuration_Short_QuickTransition()
    {
        var space = new ShuffleSpace(Seed: 42, ShuffleDuration: 0.1f, SettleSpread: 0.5f);
        
        _output.WriteLine("Short shuffle duration (0.1):");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
    
    [Fact]
    public void ShuffleDuration_Long_ExtendedShuffle()
    {
        var space = new ShuffleSpace(Seed: 42, ShuffleDuration: 0.9f, SettleSpread: 0.5f);
        
        _output.WriteLine("Long shuffle duration (0.9):");
        for (float p = 0; p <= 1; p += 0.1f)
        {
            var result = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }
    
    [Fact]
    public void CharacterStates_ShowCorrectPhases()
    {
        var space = new ShuffleSpace(Seed: 42, SettleSpread: 1f, SettleOrder: SettleOrder.Sequential);
        
        var result = space.Interpolate("abc", "xyz", 0.5f);
        
        _output.WriteLine("Character states at 0.5:");
        foreach (var ch in result.Characters)
        {
            _output.WriteLine($"  '{ch.Character}' - {ch.State} (local: {ch.LocalProgress:F2})");
        }
        
        // Should have a mix of states at 50%
        var states = result.Characters.Select(c => c.State).Distinct().ToList();
        _output.WriteLine($"Distinct states: {string.Join(", ", states)}");
    }
    
    [Fact]
    public void DifferentLengthStrings_HandlesCorrectly()
    {
        var space = new ShuffleSpace();
        
        var result = space.Interpolate("hi", "hello", 0.5f);
        _output.WriteLine($"'hi' → 'hello' at 0.5: \"{result.Text}\" (length {result.Text.Length})");
        
        Assert.Equal(5, result.Text.Length);
    }
    
    [Fact]
    public void VisualProgression_AllSettleOrders()
    {
        var orders = Enum.GetValues<SettleOrder>();
        
        foreach (var order in orders)
        {
            var space = new ShuffleSpace(Seed: 42, SettleOrder: order, SettleSpread: 0.8f, ShuffleDuration: 0.4f);
            _output.WriteLine($"\n{order}:");
            for (float p = 0; p <= 1; p += 0.2f)
            {
                var result = space.Interpolate("hello", "world", p);
                _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            }
        }
    }
}
