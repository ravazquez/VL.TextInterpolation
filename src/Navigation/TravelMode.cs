using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// How a journey travels when its space counts most in the mix (docs/DESIGN.md §3): a
/// <see cref="Walk"/> or a <see cref="Gradient"/>, each with the settings only it uses. A space
/// takes one as its <see cref="SpaceOptions.Mode"/>; left empty, the space travels its own way:
/// meaning and characters follow the line, sound, spelling and look walk.
/// </summary>
public abstract record TravelMode
{
    private protected TravelMode() { }
}

/// <summary>
/// Step from neighbor to neighbor, each step judged by the mixed distance, several paths explored
/// side by side. This is sound's own way (jour → sourd → souris → fouillis → fuie → suie → nuit),
/// spelling's and look's. Works in every space: it needs only distances and neighbors. A journey
/// whose line cannot be drawn (an endpoint without coordinates) walks too, with these settings
/// when its leading space walks and a walk's own otherwise.
/// </summary>
/// <param name="PathsExplored">
/// How many paths the walk explores side by side before it commits to one. 1 = it always takes
/// the best-looking next step and can walk into dead ends (heart → hearse → hoarse → horse → … →
/// money → mind); the default 8 backs out of them (heart → hear → head → mead → mend → mind) at
/// interactive planning cost; push to 32–64 for the best routes on a single important lerp, or
/// drop toward 1 when planning very large texts.
/// </param>
/// <param name="Drift">
/// How far a step may stray from the goal: how much farther from it, on the 0–1 distance scale, a
/// step may end up than where it started (0 = every step gets closer, which can dead-end; the
/// default 0.1 lets a walk step around one).
/// </param>
/// <param name="Surprise">
/// How much the walk prefers an element written differently from the one it steps from (letters
/// changed): a step to one spelled just like it costs up to 1 + Surprise times as much (0 = not
/// at all). In sound it finds words that sound alike and are written otherwise: shoe → shoot →
/// hoot → hat becomes shoe → sue → shoo → chute → hoot → hat at 1. Close neighbors in sound are
/// mostly spelled alike, though, so the stronger it is, the more journeys end in a jump where no
/// other lies on the way (book → brook → paprika at 1); beyond 2, many do.
/// </param>
/// <param name="Variation">
/// How far the walk may depart from its best journey for another nearly as good one (0 = always
/// the best): <paramref name="Seed"/> makes each step on offer up to 1 + Variation times as dear,
/// so every seed gives its own journey, the same one every time: wet → wed → read → rad → rat →
/// wrap → trap → drab → dry becomes wet → yep → rep → wrap → trap → drab → dry at 0.5, seed 2.
/// At 0.5 nearly every journey has several; at 0.1, about two in three.
/// </param>
/// <param name="Seed">Which variation: each seed gives its own journey (only with Variation above 0).</param>
public sealed record Walk(int PathsExplored = 8, float Drift = 0.1f, float Surprise = 0f, float Variation = 0f, int Seed = 0) : TravelMode;

/// <summary>
/// Follow the straight line from A to B through the coordinates of an
/// <see cref="ICoordinateSpace"/> (meaning, characters along their order) and pick the elements
/// lying along it. This is meaning's own way (war → battle → … → ceasefire → calm → peace) and
/// characters' (a → f → k → p → u → z). A space without coordinates walks instead.
/// </summary>
/// <param name="Drift">
/// How far a waypoint may stray from the line: how much farther from it than the closest element
/// a waypoint may sit and still be picked (0 = always the closest; the default 0.1 = up to 10%
/// farther, so a smoother chain, or the element the space's affinities prefer, can win).
/// </param>
public sealed record Gradient(float Drift = 0.1f) : TravelMode;
