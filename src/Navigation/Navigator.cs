using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Goals;
using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Travels between real elements — words or characters — through one or more spaces
/// (docs/DESIGN.md §3). The navigator owns the step-vs-progress balance; spaces only supply
/// distances/proposals (and, when they have them, coordinates), affinities only choose among
/// candidates. Two <see cref="TravelMode"/>s, each
/// space with its own: <b>Walk</b> steps neighbor-to-neighbor scored by the mixed distance;
/// <b>Gradient</b> follows the straight line through an <see cref="ICoordinateSpace"/>'s
/// coordinates and picks the elements along it. A journey travels the way of the space that
/// counts most in the mix.
/// </summary>
public sealed class Navigator
{
    private readonly IReadOnlyList<SpaceOptions> _spaces;
    private readonly float[] _scales;    // per space: the size of step a walk through it settles on, its own
    private readonly float[] _minGaps;   // per space: the smallest gap in force
    private readonly int[] _offered;     // per space: how many of its nearest neighbors it offers a walk at each step, its own
    private readonly (float Share, IAffinity Affinity, float Weight)[] _preferences; // every space's affinities, counting as much as their space
    private readonly Walk _walk;         // how the journey walks: its leading space's walk, or a walk's own
    private readonly Gradient? _gradient; // how it follows the line, when it does
    private readonly float _totalSpaceWeight;
    private readonly bool _nothingCounts;                // every space at weight 0: a journey goes straight to its goal
    private readonly ICoordinateSpace? _coordinateSpace; // the space that draws the line when the journey follows one; null when it walks
    private readonly int _gradientSteps;                 // the most steps along that line: its space's MaxSteps
    private readonly int _walkSteps;                     // the most steps a walk takes, arrival included: the MaxSteps of the most generous space
    private readonly IReadOnlyList<ILanguageAware> _languageAware; // every language-aware space in the mix
    private readonly HashSet<string> _preferredLanguages;          // the languages a Language preference in the mix asks for
    private readonly Profanity? _avoid;                  // words a journey never passes on the way

    /// <summary>
    /// Creates a navigator over one or more spaces, each with its own settings
    /// (<see cref="SpaceOptions"/>: its weight, how it travels, its steps, its affinities). When
    /// every space is at weight 0, nothing counts: a journey goes straight from its start to its
    /// goal, and two different elements are as far apart as can be (1).
    /// </summary>
    /// <param name="spaces">The spaces, each with its settings.</param>
    /// <param name="avoid">
    /// Words a journey never passes on the way, in any space or mix, line or walk: the profane
    /// ones, for instance (<see cref="Profanity"/>) — merci → mercredi may pass mer, never merde. A
    /// journey may still start or end on one. Empty: nothing is avoided.
    /// </param>
    public Navigator(IReadOnlyList<SpaceOptions> spaces, Profanity? avoid = null)
    {
        if (spaces is null || spaces.Count == 0)
            throw new ArgumentException("At least one space is required.", nameof(spaces));

        _spaces = spaces;
        _scales = spaces.Select(s => s.StepScale).ToArray();
        _minGaps = spaces.Select(s => s.MinGapInForce).ToArray();
        _offered = spaces.Select(s => s.CandidatesPerStep).ToArray();
        _avoid = avoid;
        _totalSpaceWeight = spaces.Sum(s => s.Weight);
        _nothingCounts = !spaces.Any(s => s.Weight > 0f);

        float total = _totalSpaceWeight;
        _preferences = spaces
            .SelectMany(s => (s.Affinities ?? Array.Empty<WeightedAffinity>()).Select(a => (s.Weight / total, a.Affinity, a.Weight)))
            .Where(p => p.Item1 > 0f && p.Weight != 0f)
            .ToArray();

        Granularity = spaces[0].Space.Granularity;
        foreach (var entry in spaces)
            if (entry.Space.Granularity != Granularity)
                throw new ArgumentException("All spaces in a navigator must share one granularity.", nameof(spaces));

        _languageAware = spaces.Select(s => s.Space).OfType<ILanguageAware>().ToArray();
        _preferredLanguages = spaces
            .Where(s => s.Weight > 0f)
            .SelectMany(s => s.Affinities ?? Array.Empty<WeightedAffinity>())
            .Where(a => a.Weight > 0f && a.Affinity is Language)
            .SelectMany(a => ((Language)a.Affinity).Languages)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // The journey travels the way of the space counting most, with that way's settings: by the
        // line it draws when that space follows one and has coordinates (meaning, characters), else
        // by walking (sound, spelling, look). Among spaces counting equally, one that draws a line
        // leads. A journey whose line cannot be drawn walks too: as its leading space walks, if
        // one of the spaces counting most does, or with a walk's own settings.
        float heaviest = spaces.Max(s => s.Weight);
        var leading = spaces.Where(s => s.Weight == heaviest && s.Weight > 0f).ToArray();
        var drawsTheLine = leading.FirstOrDefault(s => s.ModeInForce is Gradient && s.Space is ICoordinateSpace);
        _coordinateSpace = drawsTheLine?.Space as ICoordinateSpace;
        _gradient = drawsTheLine?.ModeInForce as Gradient;
        _walk = leading.Select(s => s.ModeInForce).OfType<Walk>().FirstOrDefault() ?? new Walk();
        _gradientSteps = drawsTheLine?.MaxStepsInForce ?? 0;
        // A space at weight 0 counts not at all: it sets no steps, and offers a walk no words.
        _walkSteps = spaces.Where(s => s.Weight > 0f).Select(s => s.MaxStepsInForce).DefaultIfEmpty(1).Max();
    }

    /// <summary>A navigator over a single space, with that space's own settings.</summary>
    /// <param name="space">The space.</param>
    /// <param name="avoid">
    /// Words a journey never passes on the way (as the other Navigator's); empty: nothing is avoided.
    /// </param>
    public Navigator(ISpace space, Profanity? avoid = null)
        : this(new[] { new SpaceOptions(space) }, avoid) { }

    /// <summary>The granularity of the space(s) this navigator moves through.</summary>
    public Granularity Granularity { get; }

    /// <summary>The spaces this navigator travels through, each with its settings.</summary>
    public IReadOnlyList<SpaceOptions> Spaces => _spaces;

    /// <summary>The mixed distance: the weighted average of each space's distance (docs/DESIGN.md §6).</summary>
    public float Distance(string a, string b)
    {
        if (_nothingCounts)
            return string.Equals(a, b, StringComparison.Ordinal) ? 0f : 1f;
        float sum = 0f;
        foreach (var entry in _spaces)
            sum += entry.Weight * entry.Space.Distance(a, b);
        return sum / _totalSpaceWeight;
    }

    // A step measured once for its three uses: the mixed distance; the step against each space's
    // own scale, mixed the same way (what the step costs); and whether it is smaller than some
    // space's MinGap (then it is no step).
    private (float Distance, float Scaled, bool TooClose) Measure(string from, string to)
    {
        float distance = 0f, scaled = 0f;
        bool tooClose = false;
        for (int i = 0; i < _spaces.Count; i++)
        {
            var entry = _spaces[i];
            float d = entry.Space.Distance(from, to);
            distance += entry.Weight * d;
            scaled += entry.Weight * d / _scales[i];
            if (entry.Weight > 0f && d < _minGaps[i]) tooClose = true;
        }
        return (distance / _totalSpaceWeight, scaled / _totalSpaceWeight, tooClose);
    }

    /// <summary>
    /// Travels a whole route, concatenating each leg's path (anchors are not duplicated
    /// at the joins). Elements already on the journey are excluded from later legs'
    /// in-between picks — a route never revisits itself (its own anchors excepted).
    /// Returns the ordered list of elements the journey passes through.
    /// </summary>
    public IReadOnlyList<string> Travel(Route route)
    {
        if (route.Anchors.Count == 0)
            return Array.Empty<string>();

        var full = new List<string> { route.Anchors[0] };
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { route.Anchors[0] };
        for (int i = 0; i < route.Anchors.Count - 1; i++)
        {
            var leg = TravelLeg(route.Anchors[i], new Fixed(route.Anchors[i + 1]), visited);
            for (int j = 1; j < leg.Count; j++)
            {
                full.Add(leg[j]);
                visited.Add(leg[j]);
            }
        }
        return full;
    }

    /// <summary>
    /// Travels a single leg from <paramref name="from"/> toward <paramref name="goal"/>, the way the
    /// space counting most travels (<see cref="SpaceOptions.Mode"/>). Gradient handles targeted legs whose endpoints have
    /// coordinates; everything else (endpoints without coordinates, an open-ended <see cref="Open"/>)
    /// walks: it explores the <see cref="Walk.PathsExplored"/> most promising
    /// partial paths side by side, so it can back out of dead ends (docs/DESIGN.md §3, §8).
    /// </summary>
    public IReadOnlyList<string> TravelLeg(string from, IGoal goal) => TravelLeg(from, goal, exclude: null);

    private IReadOnlyList<string> TravelLeg(string from, IGoal goal, ISet<string>? exclude)
    {
        if (_nothingCounts)
            return goal.Target is { } goalWord && goalWord != from ? new[] { from, goalWord } : new[] { from };

        if (_coordinateSpace is not null && goal.Target is { } destination)
        {
            var fromReadings = _coordinateSpace.CoordinatesOf(from);
            var toReadings = _coordinateSpace.CoordinatesOf(destination);
            if (fromReadings.Count > 0 && toReadings.Count > 0)
            {
                // A spelling shared by several languages has one coordinate per reading. No
                // reading is privileged: the line runs between the pair of readings that fit
                // each other best (closest) — the same rule as the mixed Distance.
                var (vFrom, vTo) = ClosestReadings(fromReadings, toReadings);
                return GradientLeg(from, destination, vFrom, vTo, exclude);
            }
            // An endpoint without coordinates: fall through to the walk, which needs only distances.
        }

        var start = new Node(null, from, 0f, goal.Remaining(from, Distance));

        // Starting at the goal's point is not being at the goal: a homophone or a translation of it
        // (night, knight) is another word, and the journey still ends on the goal's own.
        if (goal.IsReached(from, Distance))
            return goal.Target is { } goalWord && goalWord != from ? new[] { from, goalWord } : new[] { from };

        // What a candidate is to the goal, worked out once a leg: several paths propose the same words.
        var known = new Dictionary<string, (bool Arrives, float Remaining, bool NearTheGoal, bool Avoided, float Penalty)>(StringComparer.Ordinal);
        (bool Arrives, float Remaining, bool NearTheGoal, bool Avoided, float Penalty) About(string candidate)
        {
            if (!known.TryGetValue(candidate, out var about))
                known[candidate] = about = (goal.IsReached(candidate, Distance), goal.Remaining(candidate, Distance),
                    goal.Target is { } goalWord && TooClose(candidate, goalWord), Avoided(candidate), AffinityPenalty(candidate));
            return about;
        }

        var explored = new List<Node> { start };
        Node? bestArrival = null;   // cheapest path that actually reached the goal
        Node bestEffort = start;     // closest we ever got (for graceful arrival when we can't reach it)

        for (int step = 0; step < _walkSteps && explored.Count > 0; step++)
        {
            var successors = new List<Node>();

            foreach (var node in explored)
            {
                // Besides the neighbors the spaces propose, the goal itself is always a candidate: a
                // walk arrives whenever stepping onto it is worth the step, not only when the goal
                // happens to be among the proposals (the walk would wander, then jump).
                var steps = new List<(string Candidate, bool Arrives, float Remaining, float Scaled, float Penalty, float Preference)>();
                foreach (var candidate in Candidates(node.Head, node.Parent is null ? null : goal.Target))
                {
                    if (OnPath(node, candidate))
                        continue;

                    var (arrives, remaining, nearTheGoal, avoided, penalty) = About(candidate);

                    // A word to avoid is never passed on the way (the goal itself excepted).
                    if (avoided && !arrives)
                        continue;

                    // No two elements of a journey closer than a space's MinGap: not one it has
                    // passed, nor where it is going — whatever their language (pacifist …
                    // pacifista; caballo → horse).
                    if (!arrives && (nearTheGoal || PassedTooClose(node, candidate)))
                        continue;

                    // A route never revisits earlier legs' words (the goal itself excepted).
                    if (exclude is not null && exclude.Contains(candidate) && !arrives)
                        continue;

                    // Drift gate: reject steps that move too far away from the goal (docs/DESIGN.md §3).
                    if (remaining > node.Remaining + _walk.Drift)
                        continue;

                    var (d, scaled, tooClose) = Measure(node.Head, candidate);

                    // A step smaller than some space's MinGap (a near-duplicate in meaning: cat →
                    // cats) is no step, so each waypoint is distinct — unless the candidate is the
                    // goal itself. A step that does not move at all (homophones: rain → reign) is never one.
                    if ((tooClose || d <= 0f) && !arrives)
                        continue;

                    steps.Add((candidate, arrives, remaining, scaled, penalty, arrives ? 0f : WalkPreference(node.Head, candidate)));
                }

                // Affinities choose among the steps on offer — each pays only what it costs beyond the
                // best of them — so a preference never makes taking a step itself dearer (it would cut
                // the journey short: a walk preferring everyday words leapt instead of stepping).
                // The walk's own preferences (Surprise, Variation) make a step dearer in proportion
                // to its size, beyond the best step on offer: a fixed amount would weigh on every
                // small step and cut journeys short (wet → dry in 3 words, not 7). Arriving pays as
                // much as an average step on offer, so they draw the walk neither to the goal early
                // nor away from it.
                float bestPenalty = steps.Count == 0 ? 0f : steps.Min(s => s.Penalty);
                float bestPreference = steps.Where(s => !s.Arrives).Select(s => s.Preference).DefaultIfEmpty(0f).Min();
                float arrivalPreference = steps.Where(s => !s.Arrives).Select(s => s.Preference).DefaultIfEmpty(0f).Average();
                foreach (var (candidate, arrives, remaining, scaled, penalty, preference) in steps)
                {
                    // A step costs the square of its size against each space's own scale, so a walk
                    // keeps each space's pace: many small steps beat one big jump.
                    float dearer = (arrives ? arrivalPreference : preference) - bestPreference;
                    float g = node.G + scaled * scaled * (1f + dearer) + (penalty - bestPenalty);

                    // Reaching the goal's point is arriving: at the goal's own word, not at a
                    // translation of it (lleno for cheio is at distance 0 — the journey ends on cheio).
                    var next = new Node(node, arrives && goal.Target is { } goalWordItself ? goalWordItself : candidate, g, remaining);

                    if (arrives)
                    {
                        // Stepping from the start straight onto the goal is no journey. If no path
                        // through real words arrives, the graceful arrival below still ends there.
                        if (node.Parent is null)
                            continue;
                        // Natural arrival (the goal turned up as a real neighbor). Keep the cheapest.
                        if (bestArrival is null || g < bestArrival.G)
                            bestArrival = next;
                        continue;
                    }

                    // Can't beat the best arrival we already have — prune (cost only grows).
                    if (bestArrival is not null && g >= bestArrival.G)
                        continue;

                    // Toward a goal, a waypoint needs a step left after it to arrive: MaxSteps counts
                    // every step, the arrival too.
                    if (goal.Target is not null && step + 1 >= _walkSteps)
                        continue;

                    successors.Add(next);
                    if (remaining < bestEffort.Remaining)
                        bestEffort = next;
                }
            }

            if (successors.Count == 0)
                break; // every explored path is stuck

            // Keep the most promising paths: lowest (cost so far + remaining distance to goal).
            successors.Sort((a, b) => (a.G + a.Remaining).CompareTo(b.G + b.Remaining));
            explored = successors.Count > _walk.PathsExplored
                ? successors.GetRange(0, _walk.PathsExplored)
                : successors;
        }

        // Reached the goal → take the cheapest arrival. Otherwise, for a targeted goal, take the
        // closest attempt and jump to the target (graceful arrival); for an open goal, the best walk.
        Node chosen = bestArrival
                   ?? (goal.Target is not null ? bestEffort : explored.Count > 0 ? explored[0] : start);

        var result = PathOf(chosen);
        if (goal.Target is { } target && !result[^1].Equals(target, StringComparison.OrdinalIgnoreCase))
            result.Add(target);

        return result;
    }

    // What the walk's own preferences hold against a step, as a share of its cost: being written like the
    // element it steps from (Surprise), and the seed's preference for or against it (Variation).
    private float WalkPreference(string from, string to)
    {
        float preference = 0f;
        if (_walk.Surprise != 0f)
            preference += _walk.Surprise * (1f - Look.Between(from, to));
        if (_walk.Variation != 0f)
            preference += _walk.Variation * Chance(_walk.Seed, from, to);
        return preference;
    }

    // How alike two elements are written: letters changed, against the longer one (0 = same, 1 = all different).
    private static readonly EditDistance Look = new((a, b) => char.ToLowerInvariant(a) == char.ToLowerInvariant(b) ? 0f : 1f);

    // A number from 0 to 1 fixed by the seed and the step: the same every run (FNV-1a).
    private static float Chance(int seed, string from, string to)
    {
        uint hash = 2166136261u;
        void Add(int value) { hash ^= (uint)value; hash *= 16777619u; }
        Add(seed);
        foreach (char c in from) Add(c);
        Add(0);
        foreach (char c in to) Add(c);
        return hash / (float)uint.MaxValue;
    }

    // Whether a word is one to avoid: profane in one of its languages.
    private bool Avoided(string word)
        => _avoid is not null && _avoid.Holds(word) && _avoid.IsProfane(word, LanguagesOf(word));

    // Whether two elements are closer than some space's MinGap — a word and its translation
    // (perro, dog), whatever their languages. Only spaces with a MinGap can say so.
    private bool TooClose(string a, string b)
    {
        for (int i = 0; i < _spaces.Count; i++)
            if (_spaces[i].Weight > 0f && _minGaps[i] > 0f && _spaces[i].Space.Distance(a, b) < _minGaps[i])
                return true;
        return false;
    }

    // Whether a candidate is too close to an element the path has already passed.
    private bool PassedTooClose(Node node, string candidate)
    {
        for (Node? n = node; n is not null; n = n.Parent)
            if (TooClose(n.Head, candidate)) return true;
        return false;
    }

    // The explored paths share their prefixes through parent links instead of copying a list and a
    // visited set per successor; a path is materialized only once, for the chosen node.
    private static bool OnPath(Node node, string candidate)
    {
        for (Node? n = node; n is not null; n = n.Parent)
            if (n.Head.Equals(candidate, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private static List<string> PathOf(Node node)
    {
        var path = new List<string>();
        for (Node? n = node; n is not null; n = n.Parent)
            path.Add(n.Head);
        path.Reverse();
        return path;
    }

    /// <summary>
    /// The gradient leg (docs/DESIGN.md §3): draw the straight line from A to B through the space's
    /// coordinates, project every element onto it (t = its true progress from A to B,
    /// off-line = how far it sits from the line), mark a waypoint's place every 1/MaxSteps of the
    /// way (so at most MaxSteps steps, even ones), and keep a small near-the-line candidate pool
    /// around each place (Drift widens it). The path is then the
    /// ADVANCING CHAIN through that corridor: a dynamic program picks at most one word per
    /// place such that, once the journey has left its start, every waypoint sits strictly
    /// closer to the goal than the one before (no in-and-out wobble, no stepping away and back),
    /// keeping as many waypoints as can advance (a journey covers its span), with mixed path
    /// length + affinities breaking ties.
    /// </summary>
    private IReadOnlyList<string> GradientLeg(string from, string to, float[] vFrom, float[] vTo, ISet<string>? exclude = null)
    {
        var coordinateSpace = _coordinateSpace!;
        int dim = Math.Min(vFrom.Length, vTo.Length);

        var axis = new float[dim];
        float axisLen2 = 0f;
        for (int d = 0; d < dim; d++) { axis[d] = vTo[d] - vFrom[d]; axisLen2 += axis[d] * axis[d]; }
        if (axisLen2 <= 0f)
            return string.Equals(from, to, StringComparison.OrdinalIgnoreCase)
                ? new[] { from }
                : new[] { from, to };

        // A waypoint's place every 1/steps of the way: steps − 1 places between A and B, each
        // gathering the words within half a step of it.
        int steps = Math.Max(1, _gradientSteps);
        int bins = steps - 1;
        if (bins == 0) return new[] { from, to };
        const int PoolSize = 8; // candidates kept per place for Drift/blend re-ranking
        // OffLine: how far off the line a word counts, its squared distance stretched by what the
        // preferences hold against it (×(1 + penalty)²), so a word they like can win its place from
        // further off, the further the stronger they are; Affinity: that penalty.
        var pools = new List<(string Word, float OffLine, float Affinity)>[bins];

        var elements = coordinateSpace.Elements;
        for (int i = 0; i < elements.Count; i++)
        {
            string word = elements[i];
            if (word.Equals(from, StringComparison.OrdinalIgnoreCase) ||
                word.Equals(to, StringComparison.OrdinalIgnoreCase))
                continue;

            var v = coordinateSpace.CoordinateAt(i);

            float dot = 0f;
            for (int d = 0; d < dim; d++) dot += (v[d] - vFrom[d]) * axis[d];
            float t = dot / axisLen2;
            if (t <= 0f || t >= 1f) continue; // only elements genuinely between A and B

            float perp2 = 0f;
            for (int d = 0; d < dim; d++) { float off = v[d] - (vFrom[d] + t * axis[d]); perp2 += off * off; }

            float along = t * steps;
            int place = (int)MathF.Round(along, MidpointRounding.AwayFromZero);
            if (place < 1 || place > bins) continue; // within half a step of A or B: no place for a waypoint
            int bin = place - 1;
            // Words equally near the line (characters along their order all are): the one nearest
            // its place, so the steps come out even (a → f → k → p → u → z at 5, not a → b → g …).
            perp2 += 1e-6f * Math.Abs(along - place);
            var pool = pools[bin];
            // Its real distance is the least it can count as: nothing to do when even that is too far.
            if (pool is not null && pool.Count == PoolSize && perp2 >= pool[^1].OffLine) continue;

            // Words that cannot be waypoints never take a place in the pool: the start or the goal
            // again (matin, Abend on a morning → evening line, with all languages loaded, would
            // fill every place), a word an earlier leg passed, or a word to avoid.
            if ((exclude is not null && exclude.Contains(word)) || TooClose(word, from) || TooClose(word, to) || Avoided(word)) continue;

            float affinity = AffinityPenalty(word);
            float offLine = perp2 * (1f + affinity) * (1f + affinity);
            if (pool is not null && pool.Count == PoolSize && offLine >= pool[^1].OffLine) continue;

            pool ??= pools[bin] = new List<(string, float, float)>(PoolSize + 1);
            int at = pool.Count;
            while (at > 0 && offLine < pool[at - 1].OffLine) at--;
            pool.Insert(at, (word, offLine, affinity));
            if (pool.Count > PoolSize) pool.RemoveAt(PoolSize);
        }

        // Flatten the corridor: per place, the candidates within the Drift-widened band
        // (Drift 0 = only the word that counts as nearest the line; raising it admits alternatives
        // for the smoothness optimization and the affinities to choose among). Affinity
        // penalties are made RELATIVE within each place (minus the place's best), so they
        // steer which candidate wins a place without taxing the decision to include one.
        float drift = Math.Max(0f, _gradient!.Drift);
        var stages = new List<List<(string Word, float Affinity)>>(bins);
        foreach (var pool in pools)
        {
            if (pool is null) continue;
            float limit = pool[0].OffLine * (1f + drift) * (1f + drift);
            List<(string, float)>? stage = null;
            float minAffinity = float.PositiveInfinity;
            foreach (var (word, offLine, affinity) in pool)
            {
                if (offLine > limit) break; // pool is sorted by how far off the line each counts
                minAffinity = Math.Min(minAffinity, affinity);
                (stage ??= new List<(string, float)>(pool.Count)).Add((word, affinity));
            }
            if (stage is null) continue;
            for (int i = 0; i < stage.Count; i++)
                stage[i] = (stage[i].Item1, stage[i].Item2 - minAffinity);
            stages.Add(stage);
        }

        return SmoothestChain(from, to, stages);
    }

    /// <summary>
    /// The advancing chain through the corridor: dynamic programming over the per-place
    /// candidate stages, at most one word per stage. The journey LEAVES its start freely — the
    /// start anchors the line, it is not a waypoint (requiring the first waypoint to be closer
    /// to the goal than the start would collapse every close pair, e.g. king → queen, into one
    /// jump). From then on every step must ADVANCE: each waypoint sits strictly closer to the
    /// goal (mixed distance) than the one before, which is what kills the in-and-out wobble and
    /// the step-away-and-come-back. Among advancing chains, the most waypoints win (a journey
    /// covers its span — it is deliberately not a shortest path), and length (+ relative
    /// affinities) breaks ties.
    /// </summary>
    private IReadOnlyList<string> SmoothestChain(string from, string to, IReadOnlyList<List<(string Word, float Affinity)>> stages)
    {
        if (stages.Count == 0)
            return new[] { from, to };

        const float Tolerance = 1e-4f;

        // Distance-to-goal per candidate (the advance gate) — computed once.
        var remaining = new float[stages.Count][];
        for (int s = 0; s < stages.Count; s++)
        {
            remaining[s] = new float[stages[s].Count];
            for (int c = 0; c < stages[s].Count; c++)
                remaining[s][c] = Distance(stages[s][c].Word, to);
        }

        // Best known chain ending at stages[s][c]: waypoint count first, then length.
        var cost = new float[stages.Count][];
        var count = new int[stages.Count][];
        var prevStage = new int[stages.Count][];
        var prevIndex = new int[stages.Count][];

        for (int s = 0; s < stages.Count; s++)
        {
            var stage = stages[s];
            cost[s] = new float[stage.Count];
            count[s] = new int[stage.Count];
            prevStage[s] = new int[stage.Count];
            prevIndex[s] = new int[stage.Count];

            for (int c = 0; c < stage.Count; c++)
            {
                var (word, affinity) = stage[c];

                // Enter directly from the start — leaving the start is free...
                var (dFrom, _, startTooClose) = Measure(from, word);
                bool canStart = !startTooClose;
                float best = canStart ? dFrom + affinity : float.PositiveInfinity;
                int bestCount = canStart ? 1 : 0, bestS = -1, bestC = -1;

                // ...or extend any advancing chain from an earlier stage (skips allowed).
                for (int ps = 0; ps < s; ps++)
                {
                    var pCost = cost[ps];
                    for (int pc = 0; pc < pCost.Length; pc++)
                    {
                        if (float.IsPositiveInfinity(pCost[pc])) continue;
                        if (remaining[s][c] >= remaining[ps][pc]) continue; // no ground given back
                        var (d, _, tooClose) = Measure(stages[ps][pc].Word, word);
                        if (tooClose) continue; // closer than the MinGap — not a distinct waypoint
                        float total = pCost[pc] + d + affinity;
                        int totalCount = count[ps][pc] + 1;
                        if (totalCount > bestCount ||
                            (totalCount == bestCount && total < best - Tolerance))
                        {
                            best = total; bestCount = totalCount; bestS = ps; bestC = pc;
                        }
                    }
                }

                cost[s][c] = best;
                count[s][c] = bestCount;
                prevStage[s][c] = bestS;
                prevIndex[s][c] = bestC;
            }
        }

        // Close every chain with the final hop to the target: most waypoints, then shortest.
        int bestEndCount = 0, endS = -1, endC = -1;
        float bestTotal = Distance(from, to); // the no-waypoint baseline: one direct jump
        for (int s = 0; s < stages.Count; s++)
            for (int c = 0; c < stages[s].Count; c++)
            {
                if (float.IsPositiveInfinity(cost[s][c])) continue;
                float total = cost[s][c] + remaining[s][c]; // arrival is always allowed
                if (count[s][c] > bestEndCount ||
                    (count[s][c] == bestEndCount && total < bestTotal - Tolerance))
                {
                    bestTotal = total; bestEndCount = count[s][c]; endS = s; endC = c;
                }
            }

        var chain = new List<string>();
        for (int s = endS, c = endC; s >= 0;)
        {
            chain.Add(stages[s][c].Word);
            int ps = prevStage[s][c];
            int pc = prevIndex[s][c];
            s = ps; c = pc;
        }
        chain.Reverse();

        // No two waypoints closer than the MinGap: one too close to an earlier one is dropped
        // (pacifist → nonviolent → pacifista keeps pacifist and nonviolent).
        var path = new List<string>(chain.Count + 2) { from };
        foreach (var word in chain)
            if (!path.Skip(1).Any(earlier => TooClose(earlier, word)))
                path.Add(word);
        path.Add(to);
        return path;
    }

    private static (float[] From, float[] To) ClosestReadings(IReadOnlyList<float[]> from, IReadOnlyList<float[]> to)
    {
        (float[] From, float[] To) best = (from[0], to[0]);
        float bestD2 = float.PositiveInfinity;
        foreach (var a in from)
            foreach (var b in to)
            {
                float d2 = 0f;
                int dim = Math.Min(a.Length, b.Length);
                for (int d = 0; d < dim; d++) { float x = a[d] - b[d]; d2 += x * x; }
                if (d2 < bestD2) { bestD2 = d2; best = (a, b); }
            }
        return best;
    }

    private IEnumerable<string> Candidates(string head, string? target)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (target is not null) candidates.Add(target);
        for (int i = 0; i < _spaces.Count; i++)
        {
            if (_spaces[i].Weight <= 0f) continue;
            foreach (var candidate in _spaces[i].Space.Propose(head, _offered[i]))
                candidates.Add(candidate);
            // A Language preference can only choose words that are on offer: a space that knows
            // languages also offers its nearest words in the preferred ones, from a wider look.
            if (_preferredLanguages.Count > 0 && _spaces[i].Space is ILanguageAware knows)
                foreach (var candidate in _spaces[i].Space.Propose(head, _offered[i] * 6)
                             .Where(c => knows.LanguagesOf(c).Any(_preferredLanguages.Contains))
                             .Take(_offered[i]))
                    candidates.Add(candidate);
        }
        return candidates;
    }

    // A partial path being explored: where it is, the chain it came by (parent links —
    // prefixes are shared, never copied), the step cost so far (G), and how far it still is
    // from the goal (Remaining = the search heuristic).
    private sealed record Node(
        Node? Parent,
        string Head,
        float G,
        float Remaining);

    /// <summary>
    /// An element's languages: the union over every language-aware space in the mix (Phonetic,
    /// Semantic), in ordinal order — which space is listed first never matters. Empty when no
    /// space in the mix knows the element, or none is language-aware.
    /// </summary>
    public IReadOnlyList<string> LanguagesOf(string element)
    {
        if (_languageAware.Count == 0) return Array.Empty<string>();
        return _languageAware.SelectMany(space => space.LanguagesOf(element))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(l => l, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>Whether any space in the mix knows which languages its elements belong to.</summary>
    public bool KnowsLanguages => _languageAware.Count > 0;

    // What the mix's preferences hold against a candidate: each space's affinities, counting as
    // much as their space does.
    private float AffinityPenalty(string candidate)
    {
        if (_preferences.Length == 0) return 0f;
        var languages = LanguagesOf(candidate);
        float sum = 0f;
        foreach (var (share, affinity, weight) in _preferences)
            sum += share * weight * affinity.Penalty(candidate, languages);
        return sum;
    }
}
