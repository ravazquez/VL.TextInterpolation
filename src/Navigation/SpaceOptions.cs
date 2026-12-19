using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// One space in a navigator's mix, with its own settings (docs/DESIGN.md §3, §6). A navigator takes
/// one of these per space, so a space and its settings always travel together. Leave a setting
/// empty and the space's own default applies:
/// <list type="table">
/// <item><term>meaning (<see cref="Semantic"/>)</term><description>Gradient · MinGap 0.12 (near-duplicates collapse; a word, its translations and its other forms are distance 0) · MaxSteps 13 (rich journeys, up to 12 words between; more let rare words in)</description></item>
/// <item><term>sound (<see cref="Phonetic"/>)</term><description>Walk · MinGap 0 · MaxSteps 13</description></item>
/// <item><term>spelling, look (<see cref="Orthographic"/>, <see cref="Visual"/>), and spaces of your own</term><description>Walk · MinGap 0 · MaxSteps 25</description></item>
/// <item><term>characters along an order (<see cref="Ordinal"/>)</term><description>Gradient · MinGap 0 · MaxSteps one step per character (a → z takes 25 steps through all 26 letters); an order that wraps walks, forward only</description></item>
/// </list>
/// No space has affinities until you give it some. When a journey walks, each space offers it its
/// own number of nearest neighbors at every step: sound 48, every other space 24 (blind, 72 sound
/// pairs, 2026-10-31: rated good 72% at 48, 56% at 24, at the same speed).
/// </summary>
/// <param name="Space">The space.</param>
/// <param name="Weight">How much this space counts in the mix, relative to the others (1 = normal, 0 = not at all). With every space at 0, nothing counts, and a journey goes straight from its start to its goal.</param>
/// <param name="Mode">
/// How a journey travels when this space counts most in the mix, with that way's own settings: a
/// <see cref="Gradient"/> follows the straight line through the space's coordinates and picks the
/// elements along it — meaning's own way (war → battle → … → ceasefire → calm → peace) and
/// characters' (a → f → k → p → u → z); a <see cref="Walk"/> steps from neighbor to neighbor —
/// sound's own way (jour → sourd → souris → fouillis → fuie → suie → nuit), spelling's and look's.
/// A space without coordinates always walks. A line through sound is a sound texture rather than a
/// morph: halfway between two words' sounds lies no word.
/// </param>
/// <param name="MinGap">
/// How close two elements of a journey may be in this space (0 = any): no two of them, nor an
/// element and the journey's start or goal, are closer — whatever their language: a word and its
/// translation (perro, dog, distance 0), a word and its inflection (cat, cats). The goal itself is
/// always allowed.
/// </param>
/// <param name="MaxSteps">
/// The most steps a journey through this space takes, its pace: at 5, a journey moves at most 5
/// times (a → f → k → p → u → z), passing at most 4 elements on the way; at 1 it goes straight
/// from start to goal. Gradient (taken from the space that draws the line): the steps come out
/// even — characters a → z take one letter a step at 25 (every letter), five at 5; meaning passes
/// more words the more steps. Walk (a mix allows as many as its most generous space): a spelling
/// walk takes the smallest steps its words allow (light → flight → flighty → flirty → flirt →
/// dirt → dirk → dark), and fewer allowed steps make them bigger (at 2: light → delight → dark).
/// </param>
/// <param name="Affinities">
/// What this space prefers among the elements a journey could take — everyday words
/// (<see cref="Affinities.Rarity"/>), a length, languages — each with its weight. They choose which
/// elements a journey takes, never how many: along a line, an element they like can win its place
/// from further off the line; on a walk, they choose among the candidates for each step, and a
/// <see cref="Affinities.Language"/> preference brings words of its languages among them. In a mix
/// they count as much as their space does.
/// </param>
public sealed record SpaceOptions(
    ISpace Space,
    float Weight = 1f,
    TravelMode? Mode = null,
    float? MinGap = null,
    int? MaxSteps = null,
    IReadOnlyList<WeightedAffinity>? Affinities = null)
{
    /// <summary>How a journey led by this space travels: the one given, or the space's own.</summary>
    internal TravelMode ModeInForce => Mode ?? Defaults.Mode;

    /// <summary>
    /// The size of step a walk through this space settles on, the space's own: a step costs the
    /// square of its size against this scale while it saves its length in distance still to go,
    /// so a walk settles on steps of about the scale squared, halved — a letter or a sound in the
    /// word spaces (0.6: steps of about 0.18), one character along an order.
    /// </summary>
    internal float StepScale => Defaults.Scale;

    /// <summary>The smallest gap in force: the one given, or the space's own.</summary>
    internal float MinGapInForce => MinGap ?? Defaults.MinGap;

    /// <summary>The most steps in force: the one given, or the space's own.</summary>
    internal int MaxStepsInForce => MaxSteps ?? Defaults.MaxSteps;

    /// <summary>How many of its nearest neighbors this space offers a walk at each step, its own.</summary>
    internal int CandidatesPerStep => Defaults.Candidates;

    private (TravelMode Mode, float Scale, float MinGap, int MaxSteps, int Candidates) Defaults => Space switch
    {
        Semantic => (new Gradient(), 0.6f, 0.12f, 13, 24),
        // Sound walks: halfway between two words' sounds lies no word, so a line through sound
        // hops between unrelated sounds (rated 2.6 of 5 against the walk's 4.0, 2026-10-31). Its
        // 48 neighbors a step cost no more than 24: it weighs about 800 readings to find them either way.
        Phonetic => (new Walk(), 0.6f, 0f, 13, 48),
        // Characters travel along their order by Gradient; walked, this scale keeps every step to
        // one character (steps of about its square, halved).
        // An order that wraps walks forward one character a step, as far as nearly a full turn.
        Ordinal { Wraps: true } wheel => (new Walk(), MathF.Sqrt(wheel.OneCharacter), 0f, Math.Max(1, wheel.Count - 1), 24),
        Ordinal characters => (new Gradient(), MathF.Sqrt(characters.OneCharacter), 0f, Math.Max(1, characters.Count - 1), 24),
        _ => (new Walk(), 0.6f, 0f, 25, 24),
    };
}
