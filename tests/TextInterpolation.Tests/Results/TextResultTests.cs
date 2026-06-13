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
        var langs = new[] { new WordLanguage("hi", "en", 0, 2) };
        return new TextResult("hi", 0.5f, new IResultComponent[]
        {
            new CoreResult(cells),
            new LanguageResult(langs),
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
    public void Present_components_are_retrievable()
    {
        var r = Sample();
        Assert.True(r.Has<LanguageResult>());
        Assert.Equal("en", r.Get<LanguageResult>()!.Words[0].Language);
    }

    [Fact]
    public void Absent_components_return_null_not_defaults()
    {
        var r = Sample();
        Assert.False(r.Has<AgreementResult>());
        Assert.Null(r.Get<AgreementResult>());
    }

    [Fact]
    public void With_adds_a_component_without_mutating_the_original()
    {
        var r = Sample();
        var withAgreement = r.With(new AgreementResult(
            new[] { new WordAgreement("hi", 0.8f, "Orthographic", 0, 2) }));

        Assert.False(r.Has<AgreementResult>());            // original unchanged
        Assert.True(withAgreement.Has<AgreementResult>());
        Assert.Equal(0.8f, withAgreement.Get<AgreementResult>()!.Words[0].Agreement);
    }
}
