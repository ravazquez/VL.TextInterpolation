namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Travels between real words through one or more spaces (docs/DESIGN.md §6). The navigator owns
/// the step-vs-progress balance; spaces only supply distances/proposals (and, when charted,
/// coordinates), affinities only re-rank. Two <see cref="TravelMode"/>s: <b>Walk</b> steps
/// neighbour-to-neighbour scored by the mixed distance; <b>Gradient</b> follows the straight line
/// through an <see cref="ICoordinateSpace"/>'s coordinates and picks the elements along it.
/// </summary>
public sealed class Navigator
{
    private readonly IReadOnlyList<WeightedSpace> _spaces;
    private readonly IReadOnlyList<WeightedAffinity> _affinities;
    private readonly NavigatorOptions _options;
    private readonly float _totalSpaceWeight;
    private readonly ICoordinateSpace? _chart; // highest-weighted coordinate space (gradient axis provider)

    /// <summary>Creates a navigator over one or more weighted spaces and optional weighted affinities.</summary>
    public Navigator(
        IReadOnlyList<WeightedSpace> spaces,
        IReadOnlyList<WeightedAffinity>? affinities = null,
        NavigatorOptions? options = null)
    {
        if (spaces is null || spaces.Count == 0)
            throw new ArgumentException("At least one space is required.", nameof(spaces));

        _spaces = spaces;
        _affinities = affinities ?? Array.Empty<WeightedAffinity>();
        _options = options ?? new NavigatorOptions();
        _totalSpaceWeight = spaces.Sum(s => s.Weight);

        if (_totalSpaceWeight <= 0f)
            throw new ArgumentException("Space weights must sum to more than zero.", nameof(spaces));

        Granularity = spaces[0].Space.Granularity;
        foreach (var (space, _) in spaces)
            if (space.Granularity != Granularity)
                throw new ArgumentException("All spaces in a navigator must share one granularity.", nameof(spaces));

        _chart = spaces
            .Where(s => s.Space is ICoordinateSpace)
            .OrderByDescending(s => s.Weight)
            .Select(s => (ICoordinateSpace)s.Space)
            .FirstOrDefault();

        if (_options.Mode == TravelMode.Gradient && _chart is null)
            throw new ArgumentException(
                "Gradient mode needs at least one space with coordinates (an ICoordinateSpace, e.g. SemanticSpace). " +
                "Use TravelMode.Walk for distance-only spaces.", nameof(options));
    }

    /// <summary>
    /// Creates a navigator from parallel lists of spaces and weights — no tuples, the vvvv-friendly
    /// form. Wire spaces into one spread and their weights into another; missing weights default to 1.
    /// </summary>
    public Navigator(IReadOnlyList<ISpace> spaces, IReadOnlyList<float> weights, NavigatorOptions? options = null)
        : this(Combine(spaces, weights), null, options) { }

    /// <summary>Convenience constructor for a single space at full weight.</summary>
    public Navigator(ISpace space, NavigatorOptions? options = null)
        : this(new[] { new WeightedSpace(space, 1f) }, null, options) { }

    private static IReadOnlyList<WeightedSpace> Combine(IReadOnlyList<ISpace> spaces, IReadOnlyList<float> weights)
    {
        if (spaces is null || spaces.Count == 0)
            throw new ArgumentException("At least one space is required.", nameof(spaces));
        var list = new List<WeightedSpace>(spaces.Count);
        for (int i = 0; i < spaces.Count; i++)
            list.Add(new WeightedSpace(spaces[i], weights is not null && i < weights.Count ? weights[i] : 1f));
        return list;
    }

    /// <summary>The granularity of the space(s) this navigator moves through.</summary>
    public Granularity Granularity { get; }

    /// <summary>The weighted spaces this navigator travels through.</summary>
    public IReadOnlyList<WeightedSpace> Spaces => _spaces;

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
    /// Travels a single leg from <paramref name="from"/> toward <paramref name="goal"/>, using
    /// the configured <see cref="TravelMode"/>. Gradient handles targeted legs whose endpoints are
    /// charted; everything else (uncharted endpoints, an open-ended <see cref="WandererGoal"/>)
    /// walks: a beam search keeping the <see cref="NavigatorOptions.BeamWidth"/> most promising
    /// partial paths alive so it can route around dead-ends (docs/DESIGN.md §6, §8).
    /// </summary>
    public IReadOnlyList<string> Leg(string from, IGoal goal)
    {
        if (_options.Mode == TravelMode.Gradient && _chart is not null && goal.Anchor is { } destination)
        {
            var vFrom = _chart.CoordinateOf(from);
            var vTo = _chart.CoordinateOf(destination);
            if (vFrom is not null && vTo is not null)
                return GradientLeg(from, destination, vFrom, vTo);
            // Uncharted endpoint: fall through to the walk, which needs only distances.
        }

        var start = new Node(
            new List<string> { from },
            from,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from },
            0f,
            goal.Remaining(from, Distance));

        if (goal.IsReached(from, Distance))
            return start.Path;

        var beam = new List<Node> { start };
        Node? bestArrival = null;   // cheapest path that actually reached the goal
        Node bestEffort = start;     // closest we ever got (for graceful arrival when we can't reach it)

        for (int step = 0; step < _options.StepBudget && beam.Count > 0; step++)
        {
            var successors = new List<Node>();

            foreach (var node in beam)
            {
                foreach (var candidate in Candidates(node.Head))
                {
                    if (node.Visited.Contains(candidate))
                        continue;

                    float remaining = goal.Remaining(candidate, Distance);

                    // Drift gate: reject steps that move too far away from the goal (docs/DESIGN.md §6).
                    if (remaining > node.Remaining + _options.Drift)
                        continue;

                    float d = Distance(node.Head, candidate);

                    // Minimum step: skip near-synonyms / inflections (tiny moves) so each waypoint is
                    // a distinct concept — unless the candidate is the goal itself (always allowed).
                    if (d < _options.MinStep && !goal.IsReached(candidate, Distance))
                        continue;

                    // Step cost is superlinear in distance, so many small steps beat one big jump
                    // — that's what keeps the journey a smooth crawl rather than a leap.
                    float g = node.G + _options.Stride * d * d + AffinityPenalty(candidate);

                    var visited = new HashSet<string>(node.Visited, StringComparer.OrdinalIgnoreCase) { candidate };
                    var path = new List<string>(node.Path) { candidate };
                    var next = new Node(path, candidate, visited, g, remaining);

                    if (goal.IsReached(candidate, Distance))
                    {
                        // Natural arrival (the goal turned up as a real neighbour). Keep the cheapest.
                        if (bestArrival is null || g < bestArrival.G)
                            bestArrival = next;
                        continue;
                    }

                    // Can't beat the best arrival we already have — prune (cost only grows).
                    if (bestArrival is not null && g >= bestArrival.G)
                        continue;

                    successors.Add(next);
                    if (remaining < bestEffort.Remaining)
                        bestEffort = next;
                }
            }

            if (successors.Count == 0)
                break; // the whole beam is stuck

            // Keep the most promising paths: lowest (cost so far + remaining distance to goal).
            successors.Sort((a, b) => (a.G + a.Remaining).CompareTo(b.G + b.Remaining));
            beam = successors.Count > _options.BeamWidth
                ? successors.GetRange(0, _options.BeamWidth)
                : successors;
        }

        // Reached the goal → take the cheapest arrival. Otherwise, for a targeted goal, take the
        // closest attempt and jump to the anchor (graceful arrival); for a wanderer, the best walk.
        Node chosen = bestArrival
                   ?? (goal.Anchor is not null ? bestEffort : beam.Count > 0 ? beam[0] : start);

        var result = new List<string>(chosen.Path);
        if (goal.Anchor is { } target && !result[^1].Equals(target, StringComparison.OrdinalIgnoreCase))
            result.Add(target);

        return result;
    }

    /// <summary>
    /// The gradient leg (docs/DESIGN.md §6): draw the straight line from A to B through the chart's
    /// coordinates, project every charted element onto it (t = its true progress from A to B,
    /// off-line = how far it sits from the line), split the line into StepBudget segments, and pick
    /// one element per segment — so waypoints are ordered by real progress and cover the whole
    /// span. Drift widens each segment's candidate pool beyond the most on-line element; in a blend
    /// the pool is re-ranked by the mixed distance from the previous waypoint (+ affinities), so the
    /// other senses choose among the on-gradient candidates.
    /// </summary>
    private IReadOnlyList<string> GradientLeg(string from, string to, float[] vFrom, float[] vTo)
    {
        var chart = _chart!;
        int dim = Math.Min(vFrom.Length, vTo.Length);

        var axis = new float[dim];
        float axisLen2 = 0f;
        for (int d = 0; d < dim; d++) { axis[d] = vTo[d] - vFrom[d]; axisLen2 += axis[d] * axis[d]; }
        if (axisLen2 <= 0f)
            return string.Equals(from, to, StringComparison.OrdinalIgnoreCase)
                ? new[] { from }
                : new[] { from, to };

        int bins = Math.Max(1, _options.StepBudget);
        const int PoolSize = 8; // candidates kept per segment for Drift/blend re-ranking
        var pools = new List<(string Word, float OffLine)>[bins];

        var elements = chart.Elements;
        for (int i = 0; i < elements.Count; i++)
        {
            string word = elements[i];
            if (word.Equals(from, StringComparison.OrdinalIgnoreCase) ||
                word.Equals(to, StringComparison.OrdinalIgnoreCase))
                continue;

            var v = chart.CoordinateAt(i);

            float dot = 0f;
            for (int d = 0; d < dim; d++) dot += (v[d] - vFrom[d]) * axis[d];
            float t = dot / axisLen2;
            if (t <= 0f || t >= 1f) continue; // only elements genuinely between A and B

            float perp2 = 0f;
            for (int d = 0; d < dim; d++) { float off = v[d] - (vFrom[d] + t * axis[d]); perp2 += off * off; }

            int bin = Math.Min(bins - 1, (int)(t * bins));
            var pool = pools[bin] ??= new List<(string, float)>(PoolSize + 1);
            if (pool.Count == PoolSize && perp2 >= pool[^1].OffLine) continue;

            int at = pool.Count;
            while (at > 0 && perp2 < pool[at - 1].OffLine) at--;
            pool.Insert(at, (word, perp2));
            if (pool.Count > PoolSize) pool.RemoveAt(PoolSize);
        }

        var path = new List<string> { from };
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from, to };
        string prev = from;

        for (int b = 0; b < bins; b++)
        {
            var pool = pools[b];
            if (pool is null) continue;

            // Drift widens the pool: candidates within (1+Drift)² of the most on-line one may be
            // picked. Within the pool, the smoothest continuation wins — the mixed distance from
            // the previous waypoint plus affinities. Drift 0 = strictly the most on-line word;
            // raising it trades on-line-ness for smoother, more preference-shaped chains. This is
            // the same rule pure or blended, so every dial behaves identically in both.
            float limit = pool[0].OffLine * (1f + Math.Max(0f, _options.Drift)) * (1f + Math.Max(0f, _options.Drift));

            string? winner = null;
            float bestScore = float.MaxValue;
            foreach (var (word, offLine) in pool)
            {
                if (offLine > limit) break; // pool is sorted by off-line distance
                if (used.Contains(word)) continue;

                float stepD = Distance(prev, word);
                if (stepD < _options.MinStep) continue; // skip near-synonyms/inflections

                float score = stepD + AffinityPenalty(word);
                if (score < bestScore) { bestScore = score; winner = word; }
            }

            if (winner is null) continue;
            path.Add(winner);
            used.Add(winner);
            prev = winner;
        }

        path.Add(to);
        return path;
    }

    private IEnumerable<string> Candidates(string head)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (space, _) in _spaces)
            foreach (var candidate in space.Propose(head, _options.ProposalsPerStep))
                candidates.Add(candidate);
        return candidates;
    }

    // A partial path kept alive in the beam: where it is, how it got there (G = step cost so far),
    // and how far it still is from the goal (Remaining = the search heuristic).
    private sealed record Node(
        IReadOnlyList<string> Path,
        string Head,
        HashSet<string> Visited,
        float G,
        float Remaining);

    private float AffinityPenalty(string candidate)
    {
        float sum = 0f;
        foreach (var (affinity, weight) in _affinities)
            sum += weight * affinity.Penalty(candidate);
        return sum;
    }
}

/// <summary>A space paired with its blend weight in a navigator (docs/DESIGN.md §5).</summary>
public sealed record WeightedSpace(ISpace Space, float Weight);

/// <summary>An affinity paired with its weight in a navigator (docs/DESIGN.md §5).</summary>
public sealed record WeightedAffinity(IAffinity Affinity, float Weight);
