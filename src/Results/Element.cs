namespace VL.TextInterpolation.Results;

/// <summary>
/// One element on screen (docs/DESIGN.md §10): whatever journeys — a word when the navigator's
/// spaces work on words, a character when they work on characters; a block or line appearing or
/// disappearing whole is one element too. It is shown as it is at this moment, with where it
/// comes from, where it goes and how far it is. Spaces and line breaks between elements are not
/// elements.
/// </summary>
/// <param name="Text">The element as shown now, with its punctuation ("word," on the way from "cold," to "warm,").</param>
/// <param name="From">The source element it journeys from ("cold"); empty when it appears.</param>
/// <param name="To">The target element it journeys to ("warm"); empty when it disappears.</param>
/// <param name="Origin">Whether what is shown is the source element, the target element, or a tween on the way.</param>
/// <param name="Progress">How far this element is through its own journey, 0..1 — behaviors give each element its own.</param>
/// <param name="SourcePosition">Its place in the source text, counted in elements from 0 ("cold" is 0 in "cold night"); -1 when it appears.</param>
/// <param name="TargetPosition">Its place in the target text, counted the same way; -1 when it disappears.</param>
/// <param name="Languages">The languages of what is shown, when a language-aware space (meaning, sound) is in the mix; empty otherwise.</param>
/// <param name="Start">Where it starts in <see cref="TextResult.Text"/>, as a string index: the text from Start, Length long, is <see cref="Text"/>.</param>
/// <param name="Length">How long it is in <see cref="TextResult.Text"/>.</param>
public readonly record struct Element(
    string Text,
    string From,
    string To,
    ElementOrigin Origin,
    float Progress,
    int SourcePosition,
    int TargetPosition,
    IReadOnlyList<string> Languages,
    int Start,
    int Length);
