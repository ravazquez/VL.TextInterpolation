namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Walks a graph of real words from a start toward a goal (docs/DESIGN.md §6). The
/// navigator owns the step-vs-progress balance; spaces only supply distance and
/// proposals, affinities only re-rank. At each step it scores the proposed candidates,
/// picks the best, and moves there, until the goal is reached or the budget runs out.
/// </summary>
public sealed class Navigator
{
    private readonly IReadOnlyList<(ISpace Space, float Weight)> _spaces;
    private readonly IReadOnlyList<(IAffinity Affinity, float Weight)> _affinities;
    private readonly NavigatorOptions _options;
    private readonly float _totalSpaceWeight;

    /// <summary>Creates a navigator over one or more weighted spaces and optional weighted affinities.</summary>
    public Navigator(
        IReadOnlyList<(ISpace Space, float Weight)> spaces,
        IReadOnlyList<(IAffinity Affinity, float Weight)>? affinities = null,
        NavigatorOptions? options = null)
    {
        if (spaces is null || spaces.Count == 0)
            throw new ArgumentException("At least one space is required.", nameof(spaces));

        _spaces = spaces;
        _affinities = affinities ?? Array.Empty<(IAffinity, float)>();
        _options = options ?? new NavigatorOptions();
        _totalSpaceWeight = spaces.Sum(s => s.Weight);

        if (_totalSpaceWeight <= 0f)
            throw new ArgumentException("Space weights must sum to more than zero.", nameof(spaces));

        Granularity = spaces[0].Space.Granularity;
        foreach (var (space, _) in spaces)
            if (space.Granularity != Granularity)
                throw new ArgumentException("All spaces in a navigator must share one granularity.", nameof(spaces));
    }

    /// <summary>Convenience constructor for a single space at full weight.</summary>
    public Navigator(ISpace space, NavigatorOptions? options = null)
        : this(new[] { (space, 1f) }, null, options) { }

    /// <summary>The granularity of the space(s) this navigator moves through.</summary>
    public Granularity Granularity { get; }

    /// <summary>The mixed distance: the weighted average of each space's distance (docs/DESIGN.md §5).</summary>
    public float Distance(string a, string b)
    {
        float sum = 0f;
        foreach (var (space, weight) in _spaces)
            sum += weight * space.Distance(a, b);
        return sum / _totalSpaceWeight;
    }

    /// <summary>
    /// Travels a whole route, concatenating each leg's path (anchors are not duplicated
    /// at the joins). Returns the ordered list of words the journey passes through.
    /// </summary>
    public IReadOnlyList<string> Travel(Route route)
    {
        if (route.Anchors.Count == 0)
            return Array.Empty<string>();

        var full = new List<string> { route.Anchors[0] };
        for (int i = 0; i < route.Anchors.Count - 1; i++)
        {
            var leg = Leg(route.Anchors[i], new WordGoal(route.Anchors[i + 1]));
            for (int j = 1; j < leg.Count; j++)
                full.Add(leg[j]);
        }
        return full;
    }

    /// <summary>
    /// Walks a single leg from <paramref name="from"/> toward <paramref name="goal"/>.
    /// With a <see cref="WandererGoal"/> this becomes an open-ended walk (docs/DESIGN.md §8).
    /// </summary>
    public IReadOnlyList<string> Leg(string from, IGoal goal)
    {
        var path = new List<string> { from };
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
        string current = from;

        for (int step = 0; step < _options.StepBudget; step++)
        {
            if (goal.IsReached(current, Distance))
                break;

            float currentRemaining = goal.Remaining(current, Distance);
            string? best = ChooseNext(current, currentRemaining, goal, visited);

            if (best is null)
            {
                // Dead-end (drift too low to escape, or nothing proposed): jump to the
                // anchor if we have one, otherwise stop here.
                if (goal.Anchor is { } anchorWord && !current.Equals(anchorWord, StringComparison.OrdinalIgnoreCase))
                    path.Add(anchorWord);
                break;
            }

            path.Add(best);
            visited.Add(best);
            current = best;
        }

        // Graceful arrival: always end on the anchor if there is one.
        if (goal.Anchor is { } target && !path[^1].Equals(target, StringComparison.OrdinalIgnoreCase))
            path.Add(target);

        return path;
    }

    private string? ChooseNext(string current, float currentRemaining, IGoal goal, HashSet<string> visited)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (space, _) in _spaces)
            foreach (var candidate in space.Propose(current, _options.ProposalsPerStep))
                candidates.Add(candidate);

        // Always offer the anchor as a candidate so the journey can finish on it.
        if (goal.Anchor is { } anchor)
            candidates.Add(anchor);

        string? best = null;
        float bestScore = float.MaxValue;

        foreach (var candidate in candidates)
        {
            if (visited.Contains(candidate))
                continue;

            float remaining = goal.Remaining(candidate, Distance);

            // Drift gate: reject steps that move too far away from the goal (docs/DESIGN.md §6).
            if (remaining > currentRemaining + _options.Drift)
                continue;

            float score = _options.Stride * Distance(current, candidate)
                        + remaining
                        + AffinityPenalty(candidate);

            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    private float AffinityPenalty(string candidate)
    {
        float sum = 0f;
        foreach (var (affinity, weight) in _affinities)
            sum += weight * affinity.Penalty(candidate);
        return sum;
    }
}
