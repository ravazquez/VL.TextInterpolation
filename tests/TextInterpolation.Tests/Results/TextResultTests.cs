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
        var characters = new[]
        {
            new Character("h", CharacterOrigin.Source, 0.5f, 0, -1),
            new Character("i", CharacterOrigin.Invented, 0.5f, -1, -1),
        };
        return new TextResult("hi", 0.5f, new IResultComponent[]
        {
            new CoreResult(characters),
        });
    }

    [Fact]
    public void Exposes_text_progress_and_core()
    {
        var r = Sample();
        Assert.Equal("hi", r.Text);
        Assert.Equal(0.5f, r.Progress);
        Assert.NotNull(r.Core);
        Assert.Equal(2, r.Characters.Count);
    }

    [Fact]
    public void Absent_components_return_null_not_defaults()
    {
        var r = Sample();
        Assert.False(r.Has<LanguageResult>());
        Assert.Null(r.Get<LanguageResult>());
        Assert.Empty(r.Languages); // the direct output: nothing to report, never null
    }

    [Fact]
    public void Characters_and_languages_are_direct_outputs()
    {
        var r = Sample().With(new LanguageResult(new[] { new WordLanguage("hi", new[] { "en" }, 0, 2) }));
        Assert.Equal(new[] { "h", "i" }, r.Characters.Select(c => c.Text));
        Assert.Equal("en", Assert.Single(Assert.Single(r.Languages).Languages));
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
