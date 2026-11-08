namespace VL.TextInterpolation.Affinities;

/// <summary>
/// A preference that re-ranks candidates without proposing any (docs/DESIGN.md §4).
/// Returns a penalty for a candidate: 0 = no objection, higher = less preferred.
/// Affinities choose among the candidates a step has on offer: weighted, each candidate pays only
/// its penalty beyond the best candidate's, so an affinity never makes taking a step itself
/// dearer. Unlike a space, an affinity neither proposes candidates nor measures how far a step
/// goes. Each is named after
/// the quality it measures (<see cref="Length"/>, <see cref="Rarity"/>, <see cref="Language"/>).
/// Like a space, an affinity is asked from several threads at once while a lerp plans, so it
/// must be safe to read concurrently.
/// </summary>
/// <remarks>
/// Scale note: the penalty joins a different score per mode — Walk adds it to the squared step
/// (against each space's own scale), Gradient to the raw step distance — so one weight can bite
/// differently across modes. A shared normalization is an open tuning item
/// (docs/DESIGN.md §15); calibrate weights per mode for now.
/// </remarks>
public interface IAffinity
{
    /// <summary>Display name for UI / debugging.</summary>
    string Name { get; }

    /// <summary>Penalty for choosing <paramref name="candidate"/>: 0 = neutral, higher = disprefer.</summary>
    /// <param name="candidate">The element being considered (a word or a character).</param>
    /// <param name="languages">
    /// The candidate's languages, as the navigator knows them: the union over the language-aware
    /// spaces in the mix (<see cref="Navigation.Navigator.LanguagesOf"/>); empty when nothing in the
    /// mix knows the candidate.
    /// </param>
    float Penalty(string candidate, IReadOnlyList<string> languages);
}
