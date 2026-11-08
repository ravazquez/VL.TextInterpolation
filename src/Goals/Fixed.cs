namespace VL.TextInterpolation.Goals;

/// <summary>
/// A goal that pulls toward a fixed target element (a word or a character), measured by the
/// navigator's distance.
/// </summary>
public sealed class Fixed : IGoal
{
    private readonly float _epsilon;

    /// <summary>Creates a goal aiming at <paramref name="target"/>.</summary>
    /// <param name="target">The destination element.</param>
    /// <param name="epsilon">Distance below which the goal is considered reached.</param>
    public Fixed(string target, float epsilon = 0.0001f)
    {
        Target = target;
        _epsilon = epsilon;
    }

    /// <inheritdoc />
    public string? Target { get; }

    /// <inheritdoc />
    public float Remaining(string candidate, Func<string, string, float> distance)
        => distance(candidate, Target!);

    /// <inheritdoc />
    public bool IsReached(string candidate, Func<string, string, float> distance)
        => distance(candidate, Target!) <= _epsilon;
}
