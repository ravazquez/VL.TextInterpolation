namespace VL.TextInterpolation.Results;

/// <summary>
/// One visible character of the output (docs/DESIGN.md §10) — an emoji or a letter with its
/// accent is one Character — with where it came from and how far it is through its own
/// transition: the per-character data a renderer or shader animates.
/// </summary>
/// <param name="Text">The visible character.</param>
/// <param name="Origin">Whether it came from the source, the target, or was invented on the way.</param>
/// <param name="LocalProgress">How far this character is through its own transition (0..1).</param>
/// <param name="SourceIndex">Index of the source element (word or character) it travels from, or -1 (appearing, or a separator such as the space between words).</param>
/// <param name="TargetIndex">Index of the target element it travels to, or -1 (disappearing, or a separator).</param>
public readonly record struct Character(
    string Text,
    CharacterOrigin Origin,
    float LocalProgress,
    int SourceIndex = -1,
    int TargetIndex = -1
);
