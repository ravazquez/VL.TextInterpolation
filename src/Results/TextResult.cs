namespace VL.TextInterpolation.Results;

/// <summary>
/// The lerp at one moment (docs/DESIGN.md §10): the text as shown, the overall progress, and the
/// elements on screen, in one list, whatever the elements are (words or characters). Immutable.
/// </summary>
public sealed class TextResult
{
    /// <summary>Creates a result from its text, progress and elements.</summary>
    public TextResult(string text, float progress, IReadOnlyList<Element> elements)
    {
        Text = text ?? string.Empty;
        Progress = progress;
        Elements = elements ?? Array.Empty<Element>();
    }

    /// <summary>The text as shown at this moment: the dead-simple output most uses need.</summary>
    public string Text { get; }

    /// <summary>The overall progress, 0..1 (<see cref="TextLerp.Sample"/> clamps its input).</summary>
    public float Progress { get; }

    /// <summary>The elements on screen, in text order: each with where it comes from, where it goes and how far it is.</summary>
    public IReadOnlyList<Element> Elements { get; }
}
