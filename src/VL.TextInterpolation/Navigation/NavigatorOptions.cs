namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Tuning for the journey's feel (docs/DESIGN.md §6). The two independent dials are
/// <see cref="Stride"/> and <see cref="Drift"/>; <see cref="BeamWidth"/> and
/// <see cref="StepBudget"/> are the performance/quality levers. Defaults aim at the
/// "smooth, efficient crawl" cell (short stride, low drift).
/// </summary>
/// <param name="Stride">
/// Weight on step cost. <b>Higher = the navigator avoids big jumps = smaller, smoother
/// steps</b> ("shorter stride"). This is the §6 step-size mechanism; the user-facing
/// dial direction can be presented inverted in UI. (Exact default is open — §13.)
/// </param>
/// <param name="Drift">
/// How much a step may fail to make progress toward the goal, before it is rejected.
/// 0 = strict beeline (can dead-end in a local valley); raise it to let the path take
/// sideways moves and to escape dead-ends.
/// </param>
/// <param name="BeamWidth">Candidate paths kept alive. 1 = greedy; widen for better routes.</param>
/// <param name="StepBudget">Hard cap on how many steps a single leg may take.</param>
/// <param name="ProposalsPerStep">How many neighbours each space proposes per step.</param>
/// <param name="MinStep">
/// Minimum distance a single step must cover (0 = off). Each step must move at least this far,
/// so the path skips near-synonyms and inflections (cat→cats, dog→dogs, pup→pooch→doggy) and
/// each waypoint is a genuinely distinct concept. ~0.15–0.25 suits Semantic; leave 0 for the
/// character spaces. The goal itself is always allowed even if it is closer than this.
/// </param>
public sealed record NavigatorOptions(
    float Stride = 3.0f,
    float Drift = 0.1f,
    int BeamWidth = 1,
    int StepBudget = 24,
    int ProposalsPerStep = 24,
    float MinStep = 0f
);
