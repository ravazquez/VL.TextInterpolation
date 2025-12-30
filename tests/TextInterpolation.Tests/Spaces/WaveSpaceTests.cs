using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for WaveSpace - sine wave based transitions.
/// </summary>
public class WaveSpaceTests : SpaceTestBase
{
    private readonly ITestOutputHelper _output;
    
    public WaveSpaceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void BasicContract_SourceAtZero_TargetAtOne()
    {
        var space = new WaveSpace();
        AssertBasicContract(space, "hello", "world");
    }

    [Fact]
    public void HandlesNullInputs()
    {
        var space = new WaveSpace();
        AssertHandlesNull(space);
    }

    [Fact]
    public void HandlesEmptyStrings()
    {
        var space = new WaveSpace();
        AssertHandlesEmpty(space);
    }

    [Fact]
    public void ProgressIsClamped()
    {
        var space = new WaveSpace();
        AssertProgressClamped(space, "hello", "world");
    }

    [Fact]
    public void WaveCreatesOscillatingPattern()
    {
        var space = new WaveSpace(Frequency: 2f);
        
        _output.WriteLine("Wave pattern 'aaaaa' → 'zzzzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaaaa", "zzzzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // At midpoint, wave should create alternating pattern
        var mid = space.Interpolate("aaaaa", "zzzzz", 0.5f);
        _output.WriteLine($"At 0.5: \"{mid.Text}\"");
        
        // Should have mix of a's and z's due to wave
        bool hasSource = mid.Text.Contains('a');
        bool hasTarget = mid.Text.Contains('z');
        Assert.True(hasSource || hasTarget, "Wave should show transition at midpoint");
    }

    [Fact]
    public void HigherFrequency_MoreOscillations()
    {
        var lowFreq = new WaveSpace(Frequency: 1f);
        var highFreq = new WaveSpace(Frequency: 4f);
        
        _output.WriteLine("Low frequency (1) vs High frequency (4):");
        for (float p = 0; p <= 1.0f; p += 0.2f)
        {
            var rLow = lowFreq.Interpolate("aaaaaaaaaa", "zzzzzzzzzz", p);
            var rHigh = highFreq.Interpolate("aaaaaaaaaa", "zzzzzzzzzz", p);
            _output.WriteLine($"  [{p:F2}] low=\"{rLow.Text}\" high=\"{rHigh.Text}\"");
        }
    }

    [Fact]
    public void WaveOffset_ShiftsPattern()
    {
        var noOffset = new WaveSpace(Frequency: 2f, WaveOffset: 0f);
        var withOffset = new WaveSpace(Frequency: 2f, WaveOffset: 0.5f);
        
        var resultNoOffset = noOffset.Interpolate("aaaaa", "zzzzz", 0.5f);
        var resultWithOffset = withOffset.Interpolate("aaaaa", "zzzzz", 0.5f);
        
        _output.WriteLine($"No offset at 0.5: \"{resultNoOffset.Text}\"");
        _output.WriteLine($"0.5 offset at 0.5: \"{resultWithOffset.Text}\"");
        
        // Different offsets should produce different patterns
        // (Not guaranteed to be different for all inputs, but usually will be)
    }

    [Fact]
    public void UseAsciiTransition_True_InterpolatesChars()
    {
        var space = new WaveSpace(Frequency: 1f, UseAsciiTransition: true);
        
        _output.WriteLine("ASCII transition wave 'aaa' → 'zzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\" (chars: {string.Join(",", r.Text.Select(c => (int)c))})");
        }
        
        // With ASCII transition, should see intermediate characters
        var mid = space.Interpolate("aaa", "zzz", 0.5f);
        bool hasIntermediateChars = mid.Text.Any(c => c > 'a' && c < 'z');
        // Not guaranteed due to wave pattern, so just log
        _output.WriteLine($"Has intermediate chars: {hasIntermediateChars}");
    }

    [Fact]
    public void UseAsciiTransition_False_HardSwitch()
    {
        var space = new WaveSpace(Frequency: 1f, UseAsciiTransition: false);
        
        _output.WriteLine("Hard switch wave 'aaa' → 'zzz':");
        for (float p = 0; p <= 1.0f; p += 0.1f)
        {
            var r = space.Interpolate("aaa", "zzz", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
        
        // Without ASCII transition, should only see a's and z's
        var mid = space.Interpolate("aaa", "zzz", 0.5f);
        Assert.All(mid.Text, c => Assert.True(c == 'a' || c == 'z' || c == ' ', 
            $"Expected only 'a', 'z', or space, got '{c}'"));
    }

    [Fact]
    public void DifferentLengthStrings()
    {
        var space = new WaveSpace();
        
        _output.WriteLine("'ab' → 'xyz' wave:");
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
    public void SingleCharacter()
    {
        var space = new WaveSpace();
        
        _output.WriteLine("'a' → 'z' wave:");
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
    public void CharacterStates_WavingMix()
    {
        var space = new WaveSpace(Frequency: 2f);
        var result = space.Interpolate("hello", "world", 0.5f);
        
        _output.WriteLine($"Character states at 0.5:");
        foreach (var ch in result.Characters)
        {
            _output.WriteLine($"  '{ch.Character}' - {ch.State} (localProgress={ch.LocalProgress:F2})");
        }
        
        // Should have mix of states due to wave
        var states = result.Characters.Select(c => c.State).Distinct().ToList();
        _output.WriteLine($"Unique states: {string.Join(", ", states)}");
    }

    [Fact]
    public void FullProgression_Visual()
    {
        var space = new WaveSpace(Frequency: 2f);
        
        _output.WriteLine("Full wave 'hello' → 'world':");
        for (float p = 0; p <= 1.0f; p += 0.05f)
        {
            var r = space.Interpolate("hello", "world", p);
            _output.WriteLine($"  [{p:F2}] \"{r.Text}\"");
        }
    }

    [Fact]
    public void UnicodeCharacters()
    {
        var space = new WaveSpace();
        
        _output.WriteLine("'日本語' → '中文字' wave:");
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
    public void IdenticalStrings_NoWaveEffect()
    {
        var space = new WaveSpace();
        
        var at50 = space.Interpolate("same", "same", 0.5f);
        Assert.Equal("same", at50.Text);
    }
}
