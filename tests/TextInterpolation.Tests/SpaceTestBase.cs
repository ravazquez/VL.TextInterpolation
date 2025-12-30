using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Base class for space tests with common assertions and helpers.
/// </summary>
public abstract class SpaceTestBase
{
    /// <summary>
    /// Asserts that at progress=0, the result equals the source text.
    /// </summary>
    protected void AssertSourceAtZero(ITextSpace space, string from, string to)
    {
        var result = space.Interpolate(from, to, 0f);
        Assert.Equal(from, result.Text);
        Assert.Equal(0f, result.Progress);
        Assert.False(result.IsComplete);
        Assert.True(result.IsAtSource);
    }
    
    /// <summary>
    /// Asserts that at progress=1, the result equals the target text.
    /// </summary>
    protected void AssertTargetAtOne(ITextSpace space, string from, string to)
    {
        var result = space.Interpolate(from, to, 1f);
        Assert.Equal(to, result.Text);
        Assert.Equal(1f, result.Progress);
        Assert.True(result.IsComplete);
        Assert.False(result.IsAtSource);
    }
    
    /// <summary>
    /// Asserts basic contract: source at 0, target at 1.
    /// </summary>
    protected void AssertBasicContract(ITextSpace space, string from, string to)
    {
        AssertSourceAtZero(space, from, to);
        AssertTargetAtOne(space, from, to);
    }
    
    /// <summary>
    /// Tests that the space handles null inputs gracefully.
    /// </summary>
    protected void AssertHandlesNull(ITextSpace space)
    {
        var result1 = space.Interpolate(null!, "test", 0.5f);
        Assert.NotNull(result1.Text);
        
        var result2 = space.Interpolate("test", null!, 0.5f);
        Assert.NotNull(result2.Text);
        
        var result3 = space.Interpolate(null!, null!, 0.5f);
        Assert.NotNull(result3.Text);
    }
    
    /// <summary>
    /// Tests that the space handles empty strings.
    /// </summary>
    protected void AssertHandlesEmpty(ITextSpace space)
    {
        var result1 = space.Interpolate("", "test", 0.5f);
        Assert.NotNull(result1.Text);
        
        var result2 = space.Interpolate("test", "", 0.5f);
        Assert.NotNull(result2.Text);
        
        var result3 = space.Interpolate("", "", 0.5f);
        Assert.Equal("", result3.Text);
    }
    
    /// <summary>
    /// Tests that identical strings return the target immediately.
    /// </summary>
    protected void AssertIdenticalStrings(ITextSpace space)
    {
        var result = space.Interpolate("same", "same", 0.5f);
        Assert.Equal("same", result.Text);
    }
    
    /// <summary>
    /// Tests that progress is clamped to 0-1 range.
    /// </summary>
    protected void AssertProgressClamped(ITextSpace space, string from, string to)
    {
        var resultNeg = space.Interpolate(from, to, -0.5f);
        Assert.Equal(from, resultNeg.Text);
        
        var resultOver = space.Interpolate(from, to, 1.5f);
        Assert.Equal(to, resultOver.Text);
    }
    
    /// <summary>
    /// Tests that the same seed produces the same result (for randomized spaces).
    /// </summary>
    protected void AssertDeterministic(Func<ITextSpace> spaceFactory, string from, string to, float progress)
    {
        var space1 = spaceFactory();
        var space2 = spaceFactory();
        
        var result1 = space1.Interpolate(from, to, progress);
        var result2 = space2.Interpolate(from, to, progress);
        
        Assert.Equal(result1.Text, result2.Text);
    }
    
    /// <summary>
    /// Prints a visual progression for debugging.
    /// </summary>
    protected void PrintProgression(ITextSpace space, string from, string to, int steps = 10)
    {
        Console.WriteLine($"── {space.DisplayName}: \"{from}\" → \"{to}\" ──");
        for (int i = 0; i <= steps; i++)
        {
            float progress = (float)i / steps;
            var result = space.Interpolate(from, to, progress);
            Console.WriteLine($"  [{progress:F2}] \"{result.Text}\"");
        }
        Console.WriteLine();
    }
}
