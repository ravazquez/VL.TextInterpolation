using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The settings of the journey as a whole (docs/DESIGN.md §3) — how much it may stray and how
/// widely a walk searches. What depends on a space (how it travels, its smallest step, how many
/// steps it takes, what it prefers) belongs to that space: <see cref="SpaceOptions"/>.
/// </summary>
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
/// <param name="CandidatesPerStep">Walk only: how many candidates (neighbors) each space proposes per step.</param>
public sealed record NavigatorOptions(
    float Drift = 0.1f,
    int PathsExplored = 8,
    int CandidatesPerStep = 24
);
