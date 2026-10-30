using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// One space in a navigator's mix, with its own settings (docs/DESIGN.md §3, §6). A navigator takes
/// one of these per space, so a space and its settings always travel together. Leave a setting
/// empty and the space's own default applies:
/// <list type="table">
/// <item><term>meaning (<see cref="Semantic"/>)</term><description>MinStep 0.12 (near-duplicates collapse; a word, its translations and its other forms are distance 0) · MaxSteps 12 (rich journeys; more waypoints let rare words in)</description></item>
/// <item><term>sound (<see cref="Phonetic"/>)</term><description>MinStep 0 · MaxSteps 12 (a clean morph; more waypoints get noisy)</description></item>
/// <item><term>spelling, look (<see cref="Orthographic"/>, <see cref="Visual"/>), and spaces of your own</term><description>MinStep 0 · MaxSteps 24</description></item>
/// <item><term>characters along an order (<see cref="Ordinal"/>)</term><description>MinStep 0 · MaxSteps enough to pass every character (a → z visits all 26 letters)</description></item>
/// </list>
/// </summary>
/// <param name="Space">The space.</param>
/// <param name="Weight">How much this space counts in the mix, relative to the others (1 = normal, 0 = not at all).</param>
/// <param name="MinStep">
/// How close two words of a journey may be in this space (0 = any): closer than this, they are
/// the same point, whatever their language — a word and its translation (perro, dog), a word and
/// its inflection (cat, cats). No step is that small, and a journey never passes the same point
/// twice: no two of its words, nor a word and its start or goal, are that close. The goal itself
/// is always allowed.
/// </param>
/// <param name="MaxSteps">
/// The most steps a journey through this space takes — its pace. Gradient: how many pieces the
/// line is cut into, the most waypoints a journey can have, spread evenly (taken from the space
/// that draws the line): characters a → z pass every letter at 25, every fifth at 5 (a → d → i →
/// n → r → w → z); meaning passes more words the more pieces. Walk: the cap on a leg's steps (a
/// mix allows as many as its most generous space) — a spelling walk takes the smallest steps its
/// words allow (light → flight → flighty → flirty → flirt → dirt → dirk → dark), and fewer steps
/// make them bigger (at 2: light → delight → dark).
/// </param>
public sealed record SpaceOptions(
    ISpace Space,
    float Weight = 1f,
    float? MinStep = null,
    int? MaxSteps = null)
{
    /// <summary>
    /// The size of step a walk through this space settles on, the space's own: a step costs the
    /// square of its size against this scale while it saves its length in distance still to go,
    /// so a walk settles on steps of about the scale squared, halved — a letter or a sound in the
    /// word spaces (0.6: steps of about 0.18), one character along an order.
    /// </summary>
    internal float StepScale => Defaults.Scale;

    /// <summary>The smallest step in force: the one given, or the space's own.</summary>
    internal float MinStepInForce => MinStep ?? Defaults.MinStep;

    /// <summary>The most steps in force: the one given, or the space's own.</summary>
    internal int MaxStepsInForce => MaxSteps ?? Defaults.MaxSteps;

    private (float Scale, float MinStep, int MaxSteps) Defaults => Space switch
    {
        Semantic => (0.6f, 0.12f, 12),
        Phonetic => (0.6f, 0f, 12),
        // Characters travel along their order by Gradient; walked, this scale keeps every step to
        // one character (steps of about its square, halved).
        Ordinal characters => (MathF.Sqrt(characters.OneCharacter), 0f, Math.Max(1, characters.Count - 1)),
        _ => (0.6f, 0f, 24),
    };
}
