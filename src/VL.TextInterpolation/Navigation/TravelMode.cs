using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// How a journey travels when its space counts most in the mix (docs/DESIGN.md §3) — a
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
/// side by side — sound's own way (jour → sourd → souris → fouillis → fuie → suie → nuit),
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
public sealed record Walk(int PathsExplored = 8, float Drift = 0.1f) : TravelMode;

/// <summary>
/// Follow the straight line from A to B through the coordinates of an
/// <see cref="ICoordinateSpace"/> (meaning, characters along their order) and pick the elements
/// lying along it — meaning's own way (war → battle → … → ceasefire → calm → peace) and
/// characters' (a → f → k → p → u → z). A space without coordinates walks instead.
/// </summary>
/// <param name="Drift">
/// How far a waypoint may stray from the line: how much farther from it than the closest element
/// a waypoint may sit and still be picked (0 = always the closest; the default 0.1 = up to 10%
/// farther, so a smoother chain, or the element the space's affinities prefer, can win).
/// </param>
public sealed record Gradient(float Drift = 0.1f) : TravelMode;
