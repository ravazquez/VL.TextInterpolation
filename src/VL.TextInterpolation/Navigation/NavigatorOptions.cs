using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Tuning for the journey's feel (docs/DESIGN.md §3). The two independent dials are
/// <see cref="Stride"/> and <see cref="Drift"/>; <see cref="PathsExplored"/> and
/// <see cref="MaxSteps"/> are the performance/quality levers. Defaults aim at the
/// "smooth, efficient crawl" cell (short stride, low drift).
/// </summary>
/// <param name="Stride">
/// Walk only: how long a comfortable step is, in the space's own distance (0 = same … 1 = far).
/// Steps longer than the stride cost more and more (quadratically), so a <b>short stride</b>
/// gives many small, smooth steps and a <b>long stride</b> allows big leaps. Set it relative to
/// how far apart the words of your space are (a tight cluster wants a short stride).
/// </param>
/// <param name="Drift">
/// Permission to stray from the direct path — one idea, read per mode. <b>Walk:</b> how much a
/// step may fail to make progress toward the goal before it is rejected (0 = strict beeline,
/// which can dead-end; raise it to allow sideways moves). <b>Gradient:</b> how far beyond the
/// most on-line word a waypoint may sit and still be picked (0 = always the word closest to the
/// line; raise it and the smoothest continuation — mixed distance from the previous waypoint,
/// plus affinities — wins among the near-the-line candidates).
/// </param>
/// <param name="PathsExplored">
/// Walk only: how many paths the walk explores side by side before it commits to one. 1 = it
/// always takes the best-looking next step and can walk into dead ends (heart → hearse → hoarse
/// → horse → … → money → mind); the default 8 backs out of them (heart → hear → head → mead →
/// mend → mind) at interactive planning cost; push to 32–64 for the best routes on a single
/// important lerp, or drop toward 1 when planning very large texts.
/// </param>
/// <param name="MaxSteps">
/// Cap on a single leg's length. <b>Walk:</b> max steps taken. <b>Gradient:</b> the number of
/// segments the A→B line is split into = max waypoints (resolution of the gradient).
/// </param>
/// <param name="CandidatesPerStep">Walk only: how many candidates (neighbors) each space proposes per step.</param>
/// <param name="Mode">
/// How to travel (docs/DESIGN.md §3): <see cref="TravelMode.Walk"/> steps through neighbors
/// (works everywhere); <see cref="TravelMode.Gradient"/> follows the straight line through an
/// <see cref="ICoordinateSpace"/>'s coordinates (the meaning-gradient).
/// </param>
/// <param name="MinStep">
/// Minimum distance a single step must cover (0 = off). Each step must move at least this far,
/// so the path skips near-synonyms and inflections (cat→cats, dog→dogs, pup→pooch→doggy) and
/// each waypoint is a genuinely distinct concept. ~0.15–0.25 suits Semantic; leave 0 for the
/// character spaces. The goal itself is always allowed even if it is closer than this.
/// </param>
public sealed record NavigatorOptions(
    float Stride = 0.6f,
    float Drift = 0.1f,
    int PathsExplored = 8,
    int MaxSteps = 24,
    int CandidatesPerStep = 24,
    float MinStep = 0f,
    TravelMode Mode = TravelMode.Walk
);
