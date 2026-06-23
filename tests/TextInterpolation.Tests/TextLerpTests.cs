using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// End-to-end morph through the new model (docs/DESIGN.md §13): plan once, sample per
/// progress. Covers endpoints, real in-betweens, per-character origin, and word-count change.
/// </summary>
public class TextLerpTests
{
    private static readonly string[] Ladder =
    {
        "the", "cat", "cot", "cog", "dog", "cob", "bog", "dot",
        "big", "dig", "bug", "bag", "bad", "dad",
    };

    private static Navigator Nav() => new(new OrthographicSpace(Ladder));

    [Fact]
    public void Endpoints_render_source_and_target()
    {
        var morph = new TextLerp("the cat", "the dog", Nav());
        Assert.Equal("the cat", morph.Sample(0f).Text);
        Assert.Equal("the dog", morph.Sample(1f).Text);
    }

    [Fact]
    public void Midpoint_is_a_real_in_between()
    {
        var morph = new TextLerp("the cat", "the dog", Nav());
        var mid = morph.Sample(0.5f).Text;

        Assert.StartsWith("the ", mid);
        Assert.NotEqual("the cat", mid);
        Assert.NotEqual("the dog", mid);
    }

    [Fact]
    public void Core_cells_track_origin_at_the_endpoints()
    {
        var morph = new TextLerp("cat", "dog", Nav());

        var start = morph.Sample(0f);
        Assert.Equal("cat", start.Text);
        Assert.All(start.Core!.Cells, c => Assert.Equal(CellOrigin.Source, c.Origin));

        var end = morph.Sample(1f);
        Assert.Equal("dog", end.Text);
        Assert.All(end.Core!.Cells, c => Assert.Equal(CellOrigin.Target, c.Origin));
    }

    [Fact]
    public void Word_count_change_appears_and_disappears()
    {
        var morph = new TextLerp("the big cat", "the dog", Nav());
        Assert.Equal("the big cat", morph.Sample(0f).Text);
        Assert.Equal("the dog", morph.Sample(1f).Text);
    }

    [Fact]
    public void Plan_is_reusable_across_many_samples()
    {
        // Planning once, sampling a whole timeline (the real-time path).
        var morph = new TextLerp("the cat", "the dog", Nav());
        for (int i = 0; i <= 20; i++)
        {
            var r = morph.Sample(i / 20f);
            Assert.NotNull(r.Core);
            Assert.Equal(r.Text.Length, r.Core!.Cells.Count);
        }
    }
}
