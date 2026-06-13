using VL.TextInterpolation.Alignment;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;

namespace VL.TextInterpolation;

/// <summary>
/// A planned morph between two texts through a navigator (docs/DESIGN.md §13). The
/// expensive work — tokenize, align, and find every track's route — happens once in the
/// constructor; <see cref="Sample"/> only reads that plan, so animating progress is cheap
/// and real-time. Rebuild a Morph when the text or the navigator changes, not per frame.
/// </summary>
public sealed class Morph
{
    private readonly IReadOnlyList<TrackPlan> _tracks;

    /// <summary>Source text (rendered at progress 0).</summary>
    public string Source { get; }

    /// <summary>Target text (rendered at progress 1).</summary>
    public string Target { get; }

    /// <summary>
    /// Plans the morph. Expensive (graph search) — do this when inputs change, then call
    /// <see cref="Sample"/> each frame.
    /// </summary>
    /// <param name="source">Source text.</param>
    /// <param name="target">Target text.</param>
    /// <param name="navigator">The configured navigator (its space-mix, affinities, dials).</param>
    /// <param name="aligner">How to pair words; defaults to ordered alignment using the navigator's distance.</param>
    public Morph(string source, string target, Navigator navigator, IAligner? aligner = null)
    {
        Source = source ?? string.Empty;
        Target = target ?? string.Empty;

        var sourceWords = Tokenize(Source);
        var targetWords = Tokenize(Target);

        aligner ??= new OrderedAligner(substituteCost: navigator.Distance);
        var tracks = aligner.Align(sourceWords, targetWords);

        var plans = new List<TrackPlan>(tracks.Count);
        foreach (var track in tracks)
        {
            // Plan each track's route once. Morphs run the navigator; appear/disappear
            // are single-word tracks revealed/hidden over progress.
            IReadOnlyList<string> path = track.IsMorph
                ? navigator.Travel(Route.Between(track.Source!, track.Target!))
                : new[] { track.Source ?? track.Target! };

            plans.Add(new TrackPlan(track, path));
        }

        _tracks = plans;
    }

    /// <summary>Renders the morph at <paramref name="progress"/>. Cheap — only reads the plan.</summary>
    public TextResult Sample(float progress)
    {
        progress = Math.Clamp(progress, 0f, 1f);

        var text = new System.Text.StringBuilder();
        var cells = new List<CharacterCell>();
        bool first = true;

        foreach (var plan in _tracks)
        {
            string piece = plan.Render(progress, out CellOrigin origin);
            if (piece.Length == 0) continue;

            if (!first)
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

    private static IReadOnlyList<string> Tokenize(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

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

        private static string Reveal(string word, float fraction)
        {
            int n = Math.Min((int)Math.Ceiling(word.Length * fraction), word.Length);
            return n <= 0 ? string.Empty : word.Substring(0, n);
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
