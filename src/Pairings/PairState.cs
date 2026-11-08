namespace VL.TextInterpolation.Pairings;

/// <summary>What happens to a pair's unit (docs/DESIGN.md §7).</summary>
public enum PairState
{
    /// <summary>Both ends are there: the unit journeys from its source to its target.</summary>
    Travels,
    /// <summary>No source: the unit appears, typed in from its start over the second half of its progress.</summary>
    Appears,
    /// <summary>No target: the unit disappears, erased from its end over the first half of its progress.</summary>
    Disappears,
}
