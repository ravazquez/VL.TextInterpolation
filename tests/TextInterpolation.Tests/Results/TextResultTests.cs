using VL.TextInterpolation.Results;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The result (docs/DESIGN.md §10): the text as shown, the overall progress, and one list of the
/// elements on screen. Immutable.
/// </summary>
public class TextResultTests
{
    [Fact]
    public void Exposes_text_progress_and_elements()
    {
        var word = new Element("hi", "hi", "ho", ElementOrigin.Source, 0.5f, 0, 0, new[] { "en" }, 0, 2);
        var result = new TextResult("hi", 0.5f, new[] { word });

        Assert.Equal("hi", result.Text);
        Assert.Equal(0.5f, result.Progress);
        Assert.Equal(word, Assert.Single(result.Elements));
        ElementAssert.SitInTheText(result);
    }

    [Fact]
    public void Nothing_on_screen_is_an_empty_list_never_null()
    {
        var result = new TextResult("", 0f, null!);
        Assert.Equal("", result.Text);
        Assert.Empty(result.Elements);
    }
}
