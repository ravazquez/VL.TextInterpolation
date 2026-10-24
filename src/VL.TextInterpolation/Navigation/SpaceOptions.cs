using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// One space in a navigator's mix, with its own settings (docs/DESIGN.md §3, §6). A navigator takes
/// one of these per space, so a space and its settings always travel together. Leave a setting
/// empty and the space's own default applies:
/// <list type="table">
/// <item><term>meaning (<see cref="Semantic"/>)</term><description>Stride 0.6 · MinStep 0.12 (near-duplicates collapse; a word, its translations and its other forms are distance 0) · MaxSteps 12 (rich journeys; more waypoints let rare words in)</description></item>
/// <item><term>sound (<see cref="Phonetic"/>)</term><description>Stride 0.6 · MinStep 0 · MaxSteps 12 (a clean morph; more waypoints get noisy)</description></item>
/// <item><term>spelling, look (<see cref="Orthographic"/>, <see cref="Visual"/>), and spaces of your own</term><description>Stride 0.6 · MinStep 0 · MaxSteps 24</description></item>
/// <item><term>characters along an order (<see cref="Ordinal"/>)</term><description>a Stride that steps one character at a time · MinStep 0 · MaxSteps long enough to pass every character (a → z visits all 26 letters)</description></item>
/// </list>
/// </summary>
/// <param name="Space">The space.</param>
/// <param name="Weight">How much this space counts in the mix, relative to the others (1 = normal, 0 = not at all).</param>
/// <param name="Stride">
/// The pace of a walk through this space: how big a step it likes, in its own distance (0 = same
/// … 1 = far). Smaller gives more, smaller steps (spelling at 0.3: day → davy → navy → nave →
/// naive → native → negative → night); larger gives fewer, bigger ones (at 1.0: day → dag → dig →
/// nig → nigh → night).
/// Steps longer than the stride cost more and more, so a walk keeps to its pace.
/// </param>
/// <param name="MinStep">
/// How close two words of a journey may be in this space (0 = any): closer than this, they are
/// the same point, whatever their language — a word and its translation (perro, dog), a word and
/// its inflection (cat, cats). No step is that small, and a journey never passes the same point
/// twice: no two of its words, nor a word and its start or goal, are that close. The goal itself
/// is always allowed.
/// </param>
/// <param name="MaxSteps">
/// The most steps a journey through this space takes. Walk: the cap on a leg's steps (a mix
/// allows as many as its most generous space). Gradient: how many pieces the line is cut into —
/// the most waypoints a journey can have, taken from the space that draws the line.
/// </param>
public sealed record SpaceOptions(
    ISpace Space,
    float Weight = 1f,
    float? Stride = null,
    float? MinStep = null,
    int? MaxSteps = null)
{
    /// <summary>The stride in force: the one given, or the space's own.</summary>
    internal float StrideInForce => Stride ?? Defaults.Stride;

    /// <summary>The smallest step in force: the one given, or the space's own.</summary>
    internal float MinStepInForce => MinStep ?? Defaults.MinStep;

    /// <summary>The most steps in force: the one given, or the space's own.</summary>
    internal int MaxStepsInForce => MaxSteps ?? Defaults.MaxSteps;

    private (float Stride, float MinStep, int MaxSteps) Defaults => Space switch
    {
        Semantic => (0.6f, 0.12f, 12),
        Phonetic => (0.6f, 0f, 12),
        // A walk's cost grows with the square of a step (in strides) while each step saves its
        // length in distance still to go, so a walk settles on steps of about Stride²/2. This
        // stride puts that below one character: every step is one character.
        Ordinal characters => (MathF.Sqrt(characters.OneCharacter), 0f, Math.Max(1, characters.Count - 1)),
        _ => (0.6f, 0f, 24),
    };
}
