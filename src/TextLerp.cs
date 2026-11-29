using System.Collections.Concurrent;
using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Pairings;
using VL.TextInterpolation.Results;

namespace VL.TextInterpolation;

/// <summary>
/// A planned interpolation (lerp) between two texts through a navigator (docs/DESIGN.md §13). The
/// expensive work — parse structure, tokenize, pair, and find every pair's route — happens once
/// in the constructor (the routes in parallel, one per core); <see cref="Sample"/> only reads
/// that plan, so animating progress is cheap and real-time. Rebuild a TextLerp when the text or
/// the navigator changes, not per frame.
/// The navigator's granularity decides whether the elements are characters or words.
/// Structure is honored at every granularity (docs/DESIGN.md §7): blocks (paragraphs
/// separated by blank lines) and lines are paired as units of their own level, so a count
/// mismatch appears/disappears a whole line or block rather than smearing the texts flat;
/// punctuation rides its word as decoration and switches sides mid-journey.
/// </summary>
public sealed class TextLerp
{
    private readonly IReadOnlyList<BlockPlan> _blocks;
    private readonly int _elementCount; // flat behavior index space across the hierarchy
    private readonly int _longest;      // the most steps any element's journey takes (behaviors pace by it)
    private readonly Granularity _granularity;
    private readonly IReadOnlyList<IBehavior> _behaviors;
    private readonly Navigator _navigator; // its language-aware spaces report each word's languages

    /// <summary>Source text (rendered at progress 0).</summary>
    public string Source { get; }

    /// <summary>Target text (rendered at progress 1).</summary>
    public string Target { get; }

    /// <summary>
    /// Plans the lerp. Expensive (graph search) — do this when inputs change, then call
    /// <see cref="Sample"/> each frame.
    /// </summary>
    /// <param name="source">Source text.</param>
    /// <param name="target">Target text.</param>
    /// <param name="navigator">The navigator: its spaces, each with its options, and what it avoids.</param>
    /// <param name="pairing">
    /// How to pair elements: <see cref="Ordered"/> by default (each element pairs with the one in
    /// its place, except where elements both texts share line up and stay still), or
    /// <see cref="Positional"/> or <see cref="Closest"/>.
    /// </param>
    /// <param name="behaviors">
    /// Optional stack of behaviors shaping each element's local progress (stagger, wave, shuffle,
    /// typewriter — docs/DESIGN.md §5). Applied in order; null = all elements move together.
    /// </param>
    /// <param name="waypoints">
    /// Optional anchor elements every traveling pair must pass through, in order (docs/DESIGN.md
    /// §8 — extra anchors on the route): "cat → dog via night" journeys cat…night…dog. Each
    /// waypoint is one element at the navigator's granularity (a word, or a character). Pairs
    /// that don't travel (identical source and target) stay put, and so do units appearing or
    /// disappearing. Null/empty = direct A→B.
    /// </param>
    public TextLerp(string source, string target, Navigator navigator, IPairing? pairing = null,
        IReadOnlyList<IBehavior>? behaviors = null, IReadOnlyList<string>? waypoints = null)
        : this(source, target, navigator, pairing, behaviors, waypoints, CancellationToken.None)
    {
    }

    /// <summary>
    /// The same plan, stopped as soon as <paramref name="cancellation"/> is set — for
    /// <see cref="TextLerpAsync"/>, which drops a plan whose inputs changed before it was ready.
    /// </summary>
    internal TextLerp(string source, string target, Navigator navigator, IPairing? pairing,
        IReadOnlyList<IBehavior>? behaviors, IReadOnlyList<string>? waypoints, CancellationToken cancellation)
    {
        Source = source ?? string.Empty;
        Target = target ?? string.Empty;
        _granularity = navigator.Granularity;
        _behaviors = behaviors ?? Array.Empty<IBehavior>();
        _navigator = navigator;

        var via = waypoints?.Where(w => !string.IsNullOrWhiteSpace(w)).ToArray();
        var elementPairing = pairing ?? new Ordered();

        var sourceBlocks = TextStructure.Parse(Source);
        var targetBlocks = TextStructure.Parse(Target);

        // Pair blocks by their whole text; a mismatched block appears/disappears as a block.
        var blockPairs = PairStructure(
            sourceBlocks.Select(b => string.Join('\n', b)).ToArray(),
            targetBlocks.Select(b => string.Join('\n', b)).ToArray());

        var blocks = new List<BlockPlan>(blockPairs.Count);
        var traveling = new List<PairPlan>();
        int elementCount = 0;
        int sourceAt = 0, targetAt = 0; // how many elements of each text come before the next pair
        foreach (var blockPair in blockPairs)
        {
            if (blockPair.State != PairState.Travels)
            {
                var wholeBlock = blockPair.Source is not null ? sourceBlocks[blockPair.SourceIndex] : targetBlocks[blockPair.TargetIndex];
                int blockElements = wholeBlock.Sum(line => Tokenize(line, _granularity).Count);
                blocks.Add(BlockPlan.Unit(Unit(blockPair, blockElements, ref sourceAt, ref targetAt)));
                elementCount++;
                continue;
            }

            // Pair this block's lines; a mismatched line appears/disappears as a line.
            var sourceLines = sourceBlocks[blockPair.SourceIndex];
            var targetLines = targetBlocks[blockPair.TargetIndex];
            var linePairs = PairStructure(sourceLines, targetLines);

            var lines = new List<LinePlan>(linePairs.Count);
            foreach (var linePair in linePairs)
            {
                if (linePair.State != PairState.Travels)
                {
                    int lineElements = Tokenize(linePair.Source ?? linePair.Target!, _granularity).Count;
                    lines.Add(LinePlan.Unit(Unit(linePair, lineElements, ref sourceAt, ref targetAt)));
                    elementCount++;
                    continue;
                }

                lines.Add(LinePlan.Paired(PlanLine(
                    sourceLines[linePair.SourceIndex], targetLines[linePair.TargetIndex],
                    navigator, elementPairing, via, traveling, ref elementCount, ref sourceAt, ref targetAt)));
            }
            blocks.Add(BlockPlan.Paired(lines));
        }

        // Find every traveling pair's path. Paths do not depend on each other, so they are
        // found in parallel (a long text plans on every core), and a route that repeats in the
        // text is found once.
        var found = new ConcurrentDictionary<Route, Lazy<(IReadOnlyList<string>, float[]?)>>(new RouteComparer());
        Parallel.ForEach(traveling, new ParallelOptions { CancellationToken = cancellation },
            plan => plan.Travel(navigator, found));

        _blocks = blocks;
        _elementCount = elementCount;
        _longest = traveling.Count == 0 ? 0 : traveling.Max(plan => plan.Steps);
    }

    // Tokenize a paired line at the navigator's granularity, pair the elements, and plan each
    // pair; a traveling pair's route is collected in <paramref name="traveling"/>, its path
    // found afterwards. Punctuation is decoration on the word (docs/DESIGN.md §7) — the journey
    // runs on the element, and the decoration switches from source's to target's mid-element.
    private static List<PairPlan> PlanLine(string sourceLine, string targetLine, Navigator navigator,
        IPairing pairing, string[]? via, List<PairPlan> traveling, ref int elementCount, ref int sourceAt, ref int targetAt)
    {
        var sourceTokens = Tokenize(sourceLine, navigator.Granularity);
        var targetTokens = Tokenize(targetLine, navigator.Granularity);

        var pairs = pairing.Pair(
            sourceTokens.Select(t => t.Element).ToArray(),
            targetTokens.Select(t => t.Element).ToArray(),
            navigator);

        var plans = new List<PairPlan>(pairs.Count);
        foreach (var pair in pairs)
        {
            if (pair.State != PairState.Travels)
            {
                // Appear/disappear: the unit is the full decorated token, revealed/hidden whole.
                var token = pair.Source is not null
                    ? sourceTokens[pair.SourceIndex]
                    : targetTokens[pair.TargetIndex];
                string decorated = token.Prefix + token.Element + token.Suffix;
                plans.Add(new PairPlan(
                    new Pair(pair.Source is not null ? decorated : null,
                              pair.Target is not null ? decorated : null,
                              pair.SourceIndex, pair.TargetIndex),
                    decorated)
                {
                    From = pair.Source ?? string.Empty,
                    To = pair.Target ?? string.Empty,
                    SourcePosition = pair.Source is not null ? sourceAt + pair.SourceIndex : -1,
                    TargetPosition = pair.Target is not null ? targetAt + pair.TargetIndex : -1,
                });
            }
            else
            {
                var src = sourceTokens[pair.SourceIndex];
                var tgt = targetTokens[pair.TargetIndex];
                var plan = new PairPlan(pair, RouteFor(pair, via),
                    src.Prefix, src.Suffix, tgt.Prefix, tgt.Suffix)
                {
                    From = pair.Source!,
                    To = pair.Target!,
                    SourcePosition = sourceAt + pair.SourceIndex,
                    TargetPosition = targetAt + pair.TargetIndex,
                };
                plans.Add(plan);
                traveling.Add(plan);
            }
            elementCount++;
        }
        sourceAt += sourceTokens.Count;
        targetAt += targetTokens.Count;
        return plans;
    }

    // A block or line appearing or disappearing whole is one element, placed where its first
    // element would be; it holds <paramref name="count"/> elements of its own text.
    private static PairPlan Unit(Pair pair, int count, ref int sourceAt, ref int targetAt)
    {
        var plan = new PairPlan(pair, pair.Source ?? pair.Target!)
        {
            From = pair.Source ?? string.Empty,
            To = pair.Target ?? string.Empty,
            SourcePosition = pair.Source is not null ? sourceAt : -1,
            TargetPosition = pair.Target is not null ? targetAt : -1,
        };
        if (pair.Source is not null) sourceAt += count;
        else targetAt += count;
        return plan;
    }

    /// <summary>Renders the lerp at <paramref name="progress"/>. Cheap — only reads the plan.</summary>
    public TextResult Sample(float progress)
    {
        progress = Math.Clamp(progress, 0f, 1f);

        // Words are joined by spaces; characters concatenate directly. Lines are joined by
        // newlines, blocks by blank lines — the separators belong to the structure, so a
        // hidden line brings no newline with it.
        string elementSeparator = _granularity == Granularity.Character ? "" : " ";

        var text = new System.Text.StringBuilder();
        var elements = new List<Element>();
        string pending = string.Empty; // separator owed before the next emitted piece
        int elementIndex = 0;

        foreach (var block in _blocks)
        {
            bool blockEmitted = false;

            if (block.UnitPlan is { } blockUnit)
            {
                blockEmitted = Emit(blockUnit, ref elementIndex, ref pending, text, elements, progress);
            }
            else
            {
                foreach (var line in block.Lines!)
                {
                    bool lineEmitted = false;

                    if (line.UnitPlan is { } lineUnit)
                    {
                        lineEmitted = Emit(lineUnit, ref elementIndex, ref pending, text, elements, progress);
                    }
                    else
                    {
                        foreach (var plan in line.Elements!)
                        {
                            if (Emit(plan, ref elementIndex, ref pending, text, elements, progress))
                            {
                                lineEmitted = true;
                                pending = elementSeparator;
                            }
                        }
                    }

                    if (lineEmitted) { blockEmitted = true; pending = "\n"; }
                }
            }

            if (blockEmitted) pending = "\n\n";
        }

        return new TextResult(text.ToString(), progress, elements);
    }

    // Renders one plan; returns whether it produced content. The owed separator is written
    // first, so hidden elements/lines/blocks never leave stray spaces or newlines behind.
    private bool Emit(PairPlan plan, ref int elementIndex, ref string pending,
        System.Text.StringBuilder text, List<Element> elements, float progress)
    {
        float local = progress;
        foreach (var behavior in _behaviors)
            local = behavior.LocalProgress(elementIndex, _elementCount, local, plan.Steps, _longest);
        elementIndex++;

        string piece = plan.Render(local, out ElementOrigin origin, out string shown);
        if (piece.Length == 0) return false;

        text.Append(pending);
        pending = string.Empty;

        var languages = _navigator.KnowsLanguages && shown.Length > 0 ? _navigator.LanguagesOf(shown) : Array.Empty<string>();
        elements.Add(new Element(piece, plan.From, plan.To, origin, local,
            plan.SourcePosition, plan.TargetPosition, languages, text.Length, piece.Length));
        text.Append(piece);
        return true;
    }

    /// <summary>
    /// When each path word "arrives", as cumulative fractions of the journey's total distance —
    /// so sampling spends progress proportionally to how far each step actually travels, instead
    /// of giving every word an equal slice. Null = uniform (short or degenerate paths).
    /// </summary>
    private static float[]? ArrivalTimes(IReadOnlyList<string> path, Navigator navigator)
    {
        if (path.Count < 3) return null;

        var arrival = new float[path.Count];
        float total = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            total += Math.Max(navigator.Distance(path[i - 1], path[i]), 1e-4f);
            arrival[i] = total;
        }
        if (total <= 0f) return null;

        for (int i = 0; i < arrival.Length; i++)
            arrival[i] /= total;
        return arrival;
    }

    // Blocks and lines pair by how alike their texts are; one with no counterpart appears or
    // disappears whole.
    private static IReadOnlyList<Pair> PairStructure(IReadOnlyList<string> source, IReadOnlyList<string> target)
        => Alignment.Pair(source, target, (a, b) => TextStructure.NormalizedEditDistance(a, b), unpairedCost: 1.0);

    // Waypoints detour only pairs that actually travel — "the"→"the" must not take a
    // round trip through the waypoints while the words around it journey.
    private static Route RouteFor(Pair pair, IReadOnlyList<string>? via)
        => via is { Count: > 0 } &&
           !string.Equals(pair.Source, pair.Target, StringComparison.OrdinalIgnoreCase)
            ? Route.Via(pair.Source!, via, pair.Target!)
            : Route.Between(pair.Source!, pair.Target!);

    private static IReadOnlyList<(string Prefix, string Element, string Suffix)> Tokenize(string line, Granularity granularity)
    {
        if (granularity != Granularity.Character)
            return line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(TextStructure.SplitDecoration)
                .ToList();

        // Character elements are text elements (grapheme clusters), not chars — so surrogate
        // pairs (emoji) and base-plus-combining-mark sequences stay whole instead of being
        // split into broken halves. Characters carry no decoration (punctuation chars are
        // elements in their own right).
        var elements = new List<(string, string, string)>(line.Length);
        var e = System.Globalization.StringInfo.GetTextElementEnumerator(line);
        while (e.MoveNext())
            elements.Add((string.Empty, (string)e.Current, string.Empty));
        return elements;
    }

    /// <summary>A block: either paired (its lines) or a unit appearing/disappearing whole.</summary>
    private sealed class BlockPlan
    {
        public IReadOnlyList<LinePlan>? Lines { get; private init; }
        public PairPlan? UnitPlan { get; private init; }
        public static BlockPlan Paired(IReadOnlyList<LinePlan> lines) => new() { Lines = lines };
        public static BlockPlan Unit(PairPlan plan) => new() { UnitPlan = plan };
    }

    /// <summary>A line: either paired (its elements' pairs) or a unit appearing/disappearing whole.</summary>
    private sealed class LinePlan
    {
        public IReadOnlyList<PairPlan>? Elements { get; private init; }
        public PairPlan? UnitPlan { get; private init; }
        public static LinePlan Paired(IReadOnlyList<PairPlan> elements) => new() { Elements = elements };
        public static LinePlan Unit(PairPlan plan) => new() { UnitPlan = plan };
    }

    /// <summary>Two routes are the same when they pass through the same anchors, in order.</summary>
    private sealed class RouteComparer : IEqualityComparer<Route>
    {
        public bool Equals(Route? a, Route? b)
            => ReferenceEquals(a, b) || (a is not null && b is not null && a.Anchors.SequenceEqual(b.Anchors, StringComparer.Ordinal));

        public int GetHashCode(Route route)
        {
            var hash = new HashCode();
            foreach (var anchor in route.Anchors)
                hash.Add(anchor, StringComparer.Ordinal);
            return hash.ToHashCode();
        }
    }

    /// <summary>A pair plus its precomputed route — the per-pair part of the plan.</summary>
    private sealed class PairPlan
    {
        private readonly Pair _pair;
        private readonly Route? _route;      // a traveling pair's route, until Travel finds its path
        private IReadOnlyList<string> _path;
        private float[]? _arrival;           // cumulative distance fractions; null = uniform
        private readonly string _sourcePrefix = "", _sourceSuffix = "", _targetPrefix = "", _targetSuffix = "";

        /// <summary>A unit appearing or disappearing whole: its path is the unit itself.</summary>
        public PairPlan(Pair pair, string unit)
        {
            _pair = pair;
            _path = new[] { unit };
        }

        /// <summary>A traveling pair: its path is found by <see cref="Travel"/>.</summary>
        public PairPlan(Pair pair, Route route,
            string sourcePrefix, string sourceSuffix, string targetPrefix, string targetSuffix)
        {
            _pair = pair;
            _route = route;
            _path = Array.Empty<string>();
            _sourcePrefix = sourcePrefix;
            _sourceSuffix = sourceSuffix;
            _targetPrefix = targetPrefix;
            _targetSuffix = targetSuffix;
        }

        /// <summary>
        /// Finds this pair's path; called once, while planning, from several threads at once.
        /// <paramref name="found"/> is shared by the whole plan, so a route is traveled once.
        /// </summary>
        public void Travel(Navigator navigator, ConcurrentDictionary<Route, Lazy<(IReadOnlyList<string>, float[]?)>> found)
        {
            var route = _route!;
            (_path, _arrival) = found.GetOrAdd(route, _ => new Lazy<(IReadOnlyList<string>, float[]?)>(() =>
            {
                var path = navigator.Travel(route);
                return (path, ArrivalTimes(path, navigator));
            })).Value;
        }

        /// <summary>How many steps its journey takes; 0 when it stays as it is, or appears or leaves whole.</summary>
        public int Steps => _route is null ? 0 : Math.Max(0, _path.Count - 1);

        /// <summary>The source element (or whole unit) it journeys from; empty when it appears.</summary>
        public string From { get; init; } = string.Empty;

        /// <summary>The target element (or whole unit) it journeys to; empty when it disappears.</summary>
        public string To { get; init; } = string.Empty;

        /// <summary>Its place in the source text, counted in elements from 0; -1 when it appears.</summary>
        public int SourcePosition { get; init; } = -1;

        /// <summary>Its place in the target text, counted in elements from 0; -1 when it disappears.</summary>
        public int TargetPosition { get; init; } = -1;

        public string Render(float progress, out ElementOrigin origin, out string element)
        {
            if (_pair.State == PairState.Appears)
            {
                origin = ElementOrigin.Target;
                element = _pair.Target!;
                // A partially revealed multi-line unit must not end in a bare newline —
                // it would collide with the structural separator outside (\n\n\n).
                return Reveal(_pair.Target!, Math.Clamp((progress - 0.5f) * 2f, 0f, 1f)).TrimEnd('\n');
            }

            if (_pair.State == PairState.Disappears)
            {
                origin = ElementOrigin.Source;
                element = _pair.Source!;
                return Reveal(_pair.Source!, Math.Clamp(1f - progress * 2f, 0f, 1f)).TrimEnd('\n');
            }

            string current = WalkPath(progress);
            origin = current.Equals(_pair.Source, StringComparison.OrdinalIgnoreCase) ? ElementOrigin.Source
                   : current.Equals(_pair.Target, StringComparison.OrdinalIgnoreCase) ? ElementOrigin.Target
                   : ElementOrigin.Tween;
            element = current;

            // Punctuation rides the word: the source's decoration for the first half of this
            // element's journey, the target's for the second (docs/DESIGN.md §7).
            return progress < 0.5f
                ? _sourcePrefix + current + _sourceSuffix
                : _targetPrefix + current + _targetSuffix;
        }

        private int[]? _elementEnds; // computed once per pair; Reveal runs per frame

        private string Reveal(string unit, float fraction)
        {
            // Reveal whole text elements (grapheme clusters), never half a surrogate pair
            // or a bare combining mark.
            var ends = _elementEnds ??= TextElementEnds(unit);
            int n = Math.Min((int)Math.Ceiling(ends.Length * fraction), ends.Length);
            return n <= 0 ? string.Empty : unit.Substring(0, ends[n - 1]);
        }

        /// <summary>End offset (exclusive) of each text element in <paramref name="unit"/>.</summary>
        private static int[] TextElementEnds(string unit)
        {
            var ends = new List<int>(unit.Length);
            var e = System.Globalization.StringInfo.GetTextElementEnumerator(unit);
            while (e.MoveNext())
                ends.Add(e.ElementIndex + ((string)e.Current).Length);
            return ends.ToArray();
        }

        private string WalkPath(float progress)
        {
            if (_path.Count == 0) return string.Empty;
            if (_path.Count == 1) return _path[0];

            // Distance-weighted pacing: each word holds the screen in proportion to how far its
            // step actually travels, so dense clusters don't rush and big leaps don't linger.
            // Switch halfway between arrivals (the weighted generalization of rounding).
            if (_arrival is not null)
            {
                for (int i = _path.Count - 1; i >= 1; i--)
                    if (progress >= (_arrival[i - 1] + _arrival[i]) * 0.5f)
                        return _path[i];
                return _path[0];
            }

            int index = Math.Clamp((int)Math.Round(progress * (_path.Count - 1)), 0, _path.Count - 1);
            return _path[index];
        }
    }
}
