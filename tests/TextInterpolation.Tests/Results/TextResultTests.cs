using VL.TextInterpolation.Results;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests for the result-component model (docs/DESIGN.md §10): Text/Progress first-class,
/// type-keyed components, honest absence (null, not fake defaults), immutability.
/// </summary>
public class TextResultTests
{
    private static TextResult Sample()
    {
        var cells = new[]
        {
            new CharacterCell('h', CellOrigin.Source, 0.5f, 0, -1),
            new CharacterCell('i', CellOrigin.Invented, 0.5f, -1, -1),
        };
        return new TextResult("hi", 0.5f, new IResultComponent[]
        {
            new CoreResult(cells),
        });
    }

    [Fact]
    public void Exposes_text_progress_and_core()
    {
        var r = Sample();
        Assert.Equal("hi", r.Text);
        Assert.Equal(0.5f, r.Progress);
        Assert.NotNull(r.Core);
        Assert.Equal(2, r.Core!.Cells.Count);
    }

    [Fact]
    public void Absent_components_return_null_not_defaults()
    {
        var r = Sample();
        Assert.False(r.Has<LanguageResult>());
        Assert.Null(r.Get<LanguageResult>());
    }

    [Fact]
    public void With_adds_a_component_without_mutating_the_original()
    {
        var r = Sample();
        var withLanguages = r.With(new LanguageResult(
            new[] { new WordLanguage("hi", new[] { "en" }, 0, 2) }));

        Assert.False(r.Has<LanguageResult>());             // original unchanged
        Assert.True(withLanguages.Has<LanguageResult>());
        Assert.Equal("en", Assert.Single(withLanguages.Get<LanguageResult>()!.Words[0].Languages));
    }
}
