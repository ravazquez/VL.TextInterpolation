using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// What each element on screen tells a renderer (docs/DESIGN.md §10, §13): where it comes from and
/// goes (the words and their positions), whether it shows the source, the target or a tween, and
/// how far it is through its own journey (behaviors give each element its own) — exactly the
/// per-element data a patch or shader animates. Words journey through the real English vocabulary.
/// </summary>
public class ResultMetadataTests
{
    private static Navigator Nav() => new(RealData.Orthographic("en"));

    [Fact]
    public void At_the_endpoints_no_element_comes_from_the_other_side()
    {
        var lerp = new TextLerp("cat", "dog", Nav());

        Assert.All(lerp.Sample(0f).Elements, e => Assert.Equal(ElementOrigin.Source, e.Origin));
        Assert.All(lerp.Sample(1f).Elements, e => Assert.Equal(ElementOrigin.Target, e.Origin));
    }

    [Fact]
    public void Words_passed_on_the_way_are_tweens()
    {
        var lerp = new TextLerp("cat", "dog", Nav());

        bool sawTween = false;
        for (int s = 1; s < 20; s++)
        {
            var shown = Assert.Single(lerp.Sample(s / 20f).Elements);
            if (shown.Text is not ("cat" or "dog"))
            {
                sawTween = true;
                Assert.Equal(ElementOrigin.Tween, shown.Origin);
            }
        }
        Assert.True(sawTween, "the journey never left the endpoints");
    }

    [Fact]
    public void Behaviors_give_each_element_its_own_progress()
    {
        var lerp = new TextLerp("big cat", "old dog", Nav(), behaviors: new IBehavior[] { new Typewriter() });

        // At 0.5 with a typewriter the first word has finished its journey and the second has
        // not started: each element's own progress, not the global 0.5.
        var elements = lerp.Sample(0.5f).Elements;
        Assert.Equal(2, elements.Count);
        Assert.Equal(1f, elements[0].Progress);
        Assert.Equal(0f, elements[1].Progress);
    }

    [Fact]
    public void Each_element_says_where_it_comes_from_and_where_it_goes()
    {
        var elements = new TextLerp("big cat", "old dog", Nav()).Sample(0.5f).Elements;

        Assert.Equal(("big", "old", 0, 0), (elements[0].From, elements[0].To, elements[0].SourcePosition, elements[0].TargetPosition));
        Assert.Equal(("cat", "dog", 1, 1), (elements[1].From, elements[1].To, elements[1].SourcePosition, elements[1].TargetPosition));
    }

    [Fact]
    public void An_appearing_word_comes_from_nowhere_and_moves_the_words_after_it()
    {
        // the cat → the big cat: "big" has no source; "cat" is word 1 of the source, word 2 of the target.
        var elements = new TextLerp("the cat", "the big cat", Nav()).Sample(1f).Elements;

        var big = elements.Single(e => e.To == "big");
        Assert.Equal(("", -1, 1), (big.From, big.SourcePosition, big.TargetPosition));
        var cat = elements.Single(e => e.To == "cat");
        Assert.Equal((1, 2), (cat.SourcePosition, cat.TargetPosition));
    }

    [Fact]
    public void A_disappearing_word_goes_nowhere()
    {
        // big cat → old: cat travels to old, big disappears.
        var early = new TextLerp("big cat", "old", Nav()).Sample(0.1f).Elements;
        Assert.Contains(early, e => e.From == "big" && e.To == "" && e.SourcePosition == 0 && e.TargetPosition == -1);
    }

    [Fact]
    public void Positions_count_across_the_whole_text_not_per_line()
    {
        var elements = new TextLerp("red sky\ncold night", "red sky\ncold day", Nav()).Sample(1f).Elements;
        var day = elements.Single(e => e.To == "day");
        Assert.Equal(("night", 3, 3), (day.From, day.SourcePosition, day.TargetPosition));
    }

    [Fact]
    public void Spaces_and_line_breaks_are_gaps_not_elements()
    {
        var result = new TextLerp("big cat\nold dog", "big cow\nold dot", Nav()).Sample(0.5f);
        Assert.Equal(4, result.Elements.Count);
        Assert.DoesNotContain(result.Elements, e => string.IsNullOrWhiteSpace(e.Text));
        ElementAssert.SitInTheText(result);
    }
}
