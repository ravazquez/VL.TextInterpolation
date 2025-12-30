namespace VL.TextInterpolation;

/// <summary>
/// Base class for text spaces providing common functionality.
/// Derived classes should be immutable records.
/// </summary>
public abstract record TextSpaceBase : ITextSpace
{
    /// <inheritdoc />
    public abstract string DisplayName { get; }
    
    /// <inheritdoc />
    public virtual Granularity Granularity => Granularity.Character;
    
    /// <inheritdoc />
    public virtual IEnumerable<string> Tags => Enumerable.Empty<string>();
    
    /// <inheritdoc />
    public abstract string Description { get; }
    
    /// <inheritdoc />
    public InterpolationResult Interpolate(string from, string to, float progress)
    {
        // Normalize inputs
        from ??= string.Empty;
        to ??= string.Empty;
        
        // Clamp progress for standard behavior (spaces can override for extrapolation)
        progress = Math.Clamp(progress, 0f, 1f);
        
        // Edge cases
        if (progress <= 0f)
            return InterpolationResult.FromSource(from, to, DisplayName);
        
        if (progress >= 1f)
            return InterpolationResult.FromTarget(from, to, DisplayName);
        
        if (from == to)
            return InterpolationResult.FromTarget(from, to, DisplayName);
        
        // Delegate to implementation
        return InterpolateCore(from, to, progress);
    }
    
    /// <summary>
    /// Core interpolation logic. Override this in derived classes.
    /// Called only when 0 &lt; progress &lt; 1 and from != to.
    /// </summary>
    protected abstract InterpolationResult InterpolateCore(string from, string to, float progress);
    
    /// <summary>
    /// Helper to build result from character array.
    /// </summary>
    protected InterpolationResult BuildResult(
        string from, 
        string to, 
        float progress, 
        CharacterInfo[] characters)
    {
        var text = new string(characters.Select(c => c.Character).ToArray());
        
        return new InterpolationResult(
            text, 
            progress, 
            characters.ToImmutableArray(), 
            from, 
            to, 
            DisplayName);
    }
}
