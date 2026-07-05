using VL.TextInterpolation.Alignment;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;

namespace VL.TextInterpolation;

/// <summary>
/// A planned interpolation (lerp) between two texts through a navigator (docs/DESIGN.md §13). The
/// expensive work — tokenize, align, and find every track's route — happens once in the
/// constructor; <see cref="Sample"/> only reads that plan, so animating progress is cheap
/// and real-time. Rebuild a TextLerp when the text or the navigator changes, not per frame.
/// The navigator's granularity decides whether the elements are characters or words.
/// </summary>
public sealed class TextLerp
{
    private readonly IReadOnlyList<TrackPlan> _tracks;
    private readonly Granularity _granularity;
    private readonly IReadOnlyList<IBehavior> _behaviors;
    private readonly ILanguageAware? _languages; // first language-aware space, if any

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
    /// <param name="navigator">The configured navigator (its space-mix, affinities, dials).</param>
    /// <param name="aligner">How to pair elements; defaults to ordered alignment using the navigator's distance.</param>
    /// <param name="behaviors">
    /// Optional stack of behaviors shaping each element's local progress (stagger, wave, shuffle,
    /// typewriter — docs/DESIGN.md §5). Applied in order; null = all elements move together.
    /// </param>
    /// <param name="waypoints">
    /// Optional anchor elements every travelling pair must pass through, in order (docs/DESIGN.md
    /// §8 — extra anchors on the route): "cat → dog via night" journeys cat…night…dog. Each
    /// waypoint is one element at the navigator's granularity (a word, or a character). Pairs
    /// that don't travel (identical source and target) stay put; appear/disappear tracks are
    /// unaffected. Null/empty = direct A→B.
    /// </param>
    public TextLerp(string source, string target, Navigator navigator, IAligner? aligner = null,
        IReadOnlyList<IBehavior>? behaviors = null, IReadOnlyList<string>? waypoints = null)
    {
        Source = source ?? string.Empty;
        Target = target ?? string.Empty;
        _granularity = navigator.Granularity;
        _behaviors = behaviors ?? Array.Empty<IBehavior>();
        _languages = navigator.Spaces.Select(s => s.Space).OfType<ILanguageAware>().FirstOrDefault();

        var sourceUnits = Tokenize(Source, _granularity);
        var targetUnits = Tokenize(Target, _granularity);

        aligner ??= new OrderedAligner(substituteCost: navigator.Distance);
        var tracks = aligner.Align(sourceUnits, targetUnits);

        var via = waypoints?.Where(w => !string.IsNullOrWhiteSpace(w)).ToArray();

        var plans = new List<TrackPlan>(tracks.Count);
        foreach (var track in tracks)
        {
            // Plan each track's route once. Paired tracks run the navigator (through the
            // waypoints when the pair actually travels); appear/disappear are single-element
            // tracks revealed/hidden over progress.
            IReadOnlyList<string> path = track.IsPaired
                ? navigator.Travel(RouteFor(track, via))
                : new[] { track.Source ?? track.Target! };

            plans.Add(new TrackPlan(track, path, ArrivalTimes(path, navigator)));
        }

        _tracks = plans;
    }

    /// <summary>Renders the lerp at <paramref name="progress"/>. Cheap — only reads the plan.</summary>
    public TextResult Sample(float progress)
    {
        progress = Math.Clamp(progress, 0f, 1f);

        // Words are joined by spaces; characters concatenate directly (their own spaces
        // are already tokens at character granularity).
        bool spaced = _granularity != Granularity.Character;

        var text = new System.Text.StringBuilder();
        var cells = new List<CharacterCell>();
        // Per-word languages, when a language-aware space (multilingual pack) is in the mix.
        var wordLanguages = spaced && _languages is not null ? new List<WordLanguage>() : null;
        bool first = true;

        for (int i = 0; i < _tracks.Count; i++)
        {
            // Behaviors shape this element's local progress from the global progress.
            float local = progress;
            foreach (var behavior in _behaviors)
                local = behavior.LocalProgress(i, _tracks.Count, local);

            var plan = _tracks[i];
            string piece = plan.Render(local, out CellOrigin origin);
            if (piece.Length == 0) continue;

            if (spaced && !first)
            {
                text.Append(' ');
                cells.Add(new CharacterCell(' ', CellOrigin.Invented, local));
            }
            first = false;

            if (wordLanguages is not null)
            {
                string lang = _languages!.LanguageOf(piece);
                wordLanguages.Add(new WordLanguage(piece, lang.Length == 0 ? null : lang, text.Length, piece.Length));
            }

            foreach (char c in piece)
                cells.Add(new CharacterCell(c, origin, local, plan.SourcePosition, plan.TargetPosition));
            text.Append(piece);
        }

        var components = new List<IResultComponent> { new CoreResult(cells) };
        if (wordLanguages is not null)
            components.Add(new LanguageResult(wordLanguages));

        return new TextResult(text.ToString(), progress, components);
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

    // Waypoints detour only pairs that actually travel — "the"→"the" must not take a
    // round trip through the waypoints while the words around it journey.
    private static Route RouteFor(Track track, IReadOnlyList<string>? via)
        => via is { Count: > 0 } &&
           !string.Equals(track.Source, track.Target, StringComparison.OrdinalIgnoreCase)
            ? Route.Via(track.Source!, via, track.Target!)
            : Route.Between(track.Source!, track.Target!);

    private static IReadOnlyList<string> Tokenize(string text, Granularity granularity)
    {
        if (granularity != Granularity.Character)
            return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        // Character elements are text elements (grapheme clusters), not chars — so surrogate
        // pairs (emoji) and base-plus-combining-mark sequences stay whole instead of being
        // split into broken halves.
        var elements = new List<string>(text.Length);
        var e = System.Globalization.StringInfo.GetTextElementEnumerator(text);
        while (e.MoveNext())
            elements.Add((string)e.Current);
        return elements;
    }

    /// <summary>A track plus its precomputed route — the per-track part of the plan.</summary>
    private sealed class TrackPlan
    {
        private readonly Track _track;
        private readonly IReadOnlyList<string> _path;
        private readonly float[]? _arrival; // cumulative distance fractions; null = uniform

        public TrackPlan(Track track, IReadOnlyList<string> path, float[]? arrival)
        {
            _track = track;
            _path = path;
            _arrival = arrival;
        }

        /// <summary>Index of this track's unit in the source sequence, or -1 (appearing).</summary>
        public int SourcePosition => _track.SourcePosition;

        /// <summary>Index of this track's unit in the target sequence, or -1 (disappearing).</summary>
        public int TargetPosition => _track.TargetPosition;

        public string Render(float progress, out CellOrigin origin)
        {
            if (_track.IsAppearing)
            {
                origin = CellOrigin.Target;
                return Reveal(_track.Target!, Math.Clamp((progress - 0.5f) * 2f, 0f, 1f));
            }

            if (_track.IsDisappearing)
            {
                origin = CellOrigin.Source;
                return Reveal(_track.Source!, Math.Clamp(1f - progress * 2f, 0f, 1f));
            }

            string current = WalkPath(progress);
            origin = current.Equals(_track.Source, StringComparison.OrdinalIgnoreCase) ? CellOrigin.Source
                   : current.Equals(_track.Target, StringComparison.OrdinalIgnoreCase) ? CellOrigin.Target
                   : CellOrigin.Invented;
            return current;
        }

        private int[]? _elementEnds; // computed once per track; Reveal runs per frame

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
            // Switch halfway between arrivals (the weighted generalisation of rounding).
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
