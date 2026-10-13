namespace VL.TextInterpolation.Goals;

/// <summary>A goal that pulls toward a fixed target word, measured by the navigator's distance.</summary>
public sealed class WordGoal : IGoal
{
    private readonly float _epsilon;

    /// <summary>Creates a goal aiming at <paramref name="target"/>.</summary>
    /// <param name="target">The destination word.</param>
    /// <param name="epsilon">Distance below which the goal is considered reached.</param>
    public WordGoal(string target, float epsilon = 0.0001f)
    {
        Anchor = target;
        _epsilon = epsilon;
    }

    /// <inheritdoc />
    public string? Anchor { get; }

    /// <inheritdoc />
    public float Remaining(string candidate, Func<string, string, float> distance)
        => distance(candidate, Anchor!);

    /// <inheritdoc />
    public bool IsReached(string candidate, Func<string, string, float> distance)
        => distance(candidate, Anchor!) <= _epsilon;
}
