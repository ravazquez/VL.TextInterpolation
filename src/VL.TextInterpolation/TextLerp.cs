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
    public TextLerp(string source, string target, Navigator navigator, IAligner? aligner = null)
    {
        Source = source ?? string.Empty;
        Target = target ?? string.Empty;
        _granularity = navigator.Granularity;

        var sourceUnits = Tokenize(Source, _granularity);
        var targetUnits = Tokenize(Target, _granularity);

        aligner ??= new OrderedAligner(substituteCost: navigator.Distance);
        var tracks = aligner.Align(sourceUnits, targetUnits);

        var plans = new List<TrackPlan>(tracks.Count);
        foreach (var track in tracks)
        {
            // Plan each track's route once. Paired tracks run the navigator; appear/disappear
            // are single-element tracks revealed/hidden over progress.
            IReadOnlyList<string> path = track.IsPaired
                ? navigator.Travel(Route.Between(track.Source!, track.Target!))
                : new[] { track.Source ?? track.Target! };

            plans.Add(new TrackPlan(track, path));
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
        bool first = true;

        foreach (var plan in _tracks)
        {
            string piece = plan.Render(progress, out CellOrigin origin);
            if (piece.Length == 0) continue;

            if (spaced && !first)
            {
                text.Append(' ');
                cells.Add(new CharacterCell(' ', CellOrigin.Invented, progress));
            }
            first = false;

            foreach (char c in piece)
                cells.Add(new CharacterCell(c, origin, progress));
            text.Append(piece);
        }

        return new TextResult(text.ToString(), progress, new IResultComponent[] { new CoreResult(cells) });
    }

    private static IReadOnlyList<string> Tokenize(string text, Granularity granularity)
        => granularity == Granularity.Character
            ? text.Select(c => c.ToString()).ToList()
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>A track plus its precomputed route — the per-track part of the plan.</summary>
    private sealed class TrackPlan
    {
        private readonly Track _track;
        private readonly IReadOnlyList<string> _path;

        public TrackPlan(Track track, IReadOnlyList<string> path)
        {
            _track = track;
            _path = path;
        }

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

            string current = WalkPath(_path, progress);
            origin = current.Equals(_track.Source, StringComparison.OrdinalIgnoreCase) ? CellOrigin.Source
                   : current.Equals(_track.Target, StringComparison.OrdinalIgnoreCase) ? CellOrigin.Target
                   : CellOrigin.Invented;
            return current;
        }

        private static string Reveal(string unit, float fraction)
        {
            int n = Math.Min((int)Math.Ceiling(unit.Length * fraction), unit.Length);
            return n <= 0 ? string.Empty : unit.Substring(0, n);
        }

        private static string WalkPath(IReadOnlyList<string> path, float progress)
        {
            if (path.Count == 0) return string.Empty;
            if (path.Count == 1) return path[0];
            int index = Math.Clamp((int)Math.Round(progress * (path.Count - 1)), 0, path.Count - 1);
            return path[index];
        }
    }
}
