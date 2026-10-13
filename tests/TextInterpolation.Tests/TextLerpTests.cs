using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// End-to-end lerp through the new model (docs/DESIGN.md §13): plan once, sample per
/// progress. Covers endpoints, real in-betweens, per-character origin, and word-count change.
/// </summary>
public class TextLerpTests
{
    private static readonly string[] Ladder =
    {
        "the", "cat", "cot", "cog", "dog", "cob", "bog", "dot",
        "big", "dig", "bug", "bag", "bad", "dad",
    };

    private static Navigator Nav() => new(new Orthographic(Ladder));

    [Fact]
    public void Endpoints_render_source_and_target()
    {
        var lerp = new TextLerp("the cat", "the dog", Nav());
        Assert.Equal("the cat", lerp.Sample(0f).Text);
        Assert.Equal("the dog", lerp.Sample(1f).Text);
    }

    [Fact]
    public void Midpoint_is_a_real_in_between()
    {
        var lerp = new TextLerp("the cat", "the dog", Nav());
        var mid = lerp.Sample(0.5f).Text;

        Assert.StartsWith("the ", mid);
        Assert.NotEqual("the cat", mid);
        Assert.NotEqual("the dog", mid);
    }

    [Fact]
    public void Characters_track_origin_at_the_endpoints()
    {
        var lerp = new TextLerp("cat", "dog", Nav());

        var start = lerp.Sample(0f);
        Assert.Equal("cat", start.Text);
        Assert.All(start.Characters, c => Assert.Equal(CharacterOrigin.Source, c.Origin));

        var end = lerp.Sample(1f);
        Assert.Equal("dog", end.Text);
        Assert.All(end.Characters, c => Assert.Equal(CharacterOrigin.Target, c.Origin));
    }

    [Fact]
    public void Word_count_change_appears_and_disappears()
    {
        var lerp = new TextLerp("the big cat", "the dog", Nav());
        Assert.Equal("the big cat", lerp.Sample(0f).Text);
        Assert.Equal("the dog", lerp.Sample(1f).Text);
    }

    [Fact]
    public void Plan_is_reusable_across_many_samples()
    {
        // Planning once, sampling a whole timeline (the real-time path).
        var lerp = new TextLerp("the cat", "the dog", Nav());
        for (int i = 0; i <= 20; i++)
        {
            var r = lerp.Sample(i / 20f);
            Assert.NotNull(r.Core);
            Assert.Equal(r.Text, string.Concat(r.Characters.Select(c => c.Text))); // the characters spell the text exactly
        }
    }
}
