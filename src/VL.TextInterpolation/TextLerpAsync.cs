using VL.Core.Import;
using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Pairings;

namespace VL.TextInterpolation;

/// <summary>
/// TextLerp (Async): plans a <see cref="TextLerp"/> in the background, so the patch never waits
/// for it. It plans again whenever an input changes (a new navigator or pairing counts as a
/// change; behaviors count when their settings differ) and drops a plan whose inputs changed
/// before it was ready. Output keeps
/// the last plan until the new one is ready; until the first one is, it is the source text
/// standing still, so Sample always has something to show. In Progress is on while planning,
/// On Completed for the one frame a plan finishes. A plan that fails shows its error on the
/// node, as TextLerp does.
/// </summary>
[ProcessNode(Name = "TextLerp (Async)", Category = "TextInterpolation", Tags = "morph,interpolate,tween,animate")]
public sealed class TextLerpAsync : IDisposable
{
    private readonly BackgroundWork<TextLerp> _work = new();
    private TextLerp? _still;
    private string? _source, _target;
    private Navigator? _navigator;
    private IPairing? _pairing;
    private IBehavior[] _behaviors = Array.Empty<IBehavior>();
    private string[] _waypoints = Array.Empty<string>();
    private bool _started;

    /// <param name="source">Source text.</param>
    /// <param name="target">Target text.</param>
    /// <param name="navigator">The navigator: its spaces, each with its options, and what it avoids.</param>
    /// <param name="pairing">How to pair elements (as TextLerp's); empty: <see cref="Ordered"/>.</param>
    /// <param name="behaviors">The behaviors shaping each element's progress (as TextLerp's).</param>
    /// <param name="waypoints">Elements every traveling pair passes through, in order (as TextLerp's).</param>
    /// <param name="output">The last plan; until the first one is ready, the source text standing still.</param>
    /// <param name="inProgress">On while planning.</param>
    /// <param name="onCompleted">On for the one frame a plan finishes.</param>
    public void Update(string source, string target, Navigator navigator, IPairing? pairing,
        IReadOnlyList<IBehavior>? behaviors, IReadOnlyList<string>? waypoints,
        out TextLerp? output, out bool inProgress, out bool onCompleted)
    {
        var behaviorsNow = (behaviors ?? Array.Empty<IBehavior>()).ToArray();
        var waypointsNow = (waypoints ?? Array.Empty<string>()).ToArray();
        if (!_started || source != _source || target != _target || navigator != _navigator || pairing != _pairing ||
            !behaviorsNow.SequenceEqual(_behaviors) || !waypointsNow.SequenceEqual(_waypoints))
        {
            (_source, _target, _navigator, _pairing, _behaviors, _waypoints) = (source, target, navigator, pairing, behaviorsNow, waypointsNow);
            _started = true;
            _work.Start(cancellation => new TextLerp(source, target, navigator, pairing, behaviorsNow, waypointsNow, cancellation));
            if (_work.Result is null)
                _still = new TextLerp(source, source, navigator, pairing, behaviorsNow);
        }
        onCompleted = _work.Poll();
        output = _work.Result ?? _still;
        inProgress = _work.InProgress;
    }

    public void Dispose() => _work.Dispose();
}
