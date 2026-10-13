using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The per-character metadata a renderer consumes (docs/DESIGN.md §10, §13): character origins tell
/// where each character came from, and behaviors write each element's LOCAL progress into its characters —
/// exactly the per-character instance data a shader needs.
/// </summary>
public class ResultMetadataTests
{
    private static readonly string[] Ladder = { "cat", "cot", "cog", "dog", "the" };

    private static TextLerp CatDog(IBehavior[]? behaviors = null)
        => new("cat", "dog", new Navigator(new Orthographic(Ladder)), behaviors: behaviors);

    [Fact]
    public void At_the_endpoints_no_character_comes_from_the_other_side()
    {
        var lerp = CatDog();

        Assert.DoesNotContain(lerp.Sample(0f).Characters, c => c.Origin == CharacterOrigin.Target);
        Assert.DoesNotContain(lerp.Sample(1f).Characters, c => c.Origin == CharacterOrigin.Source);
    }

    [Fact]
    public void In_between_words_are_marked_invented()
    {
        var lerp = CatDog();

        // Somewhere mid-journey the rendered word is neither source nor target (cot/cog)…
        bool sawInvented = false;
        for (int s = 1; s < 20; s++)
        {
            var r = lerp.Sample(s / 20f);
            if (r.Text != "cat" && r.Text != "dog")
            {
                sawInvented = true;
                Assert.All(r.Characters, c => Assert.Equal(CharacterOrigin.Invented, c.Origin));
            }
        }
        Assert.True(sawInvented, "the journey never left the endpoints");
    }

    [Fact]
    public void Behaviors_write_local_progress_into_the_characters()
    {
        var vocab = new[] { "aa", "bb", "xx", "yy" };
        var nav = new Navigator(new Orthographic(vocab, maxEditDistance: 2));
        var lerp = new TextLerp("aa bb", "xx yy", nav, behaviors: new IBehavior[] { new Typewriter() });

        // At 0.5 with a typewriter: the first word's characters are DONE (local 1), the second's
        // haven't started (local 0) — per-element local progress, not the global 0.5.
        var characters = lerp.Sample(0.5f).Characters;
        var firstWord = characters.TakeWhile(c => c.Text != " ").ToList();
        var secondWord = characters.SkipWhile(c => c.Text != " ").Skip(1).ToList();

        Assert.All(firstWord, c => Assert.Equal(1f, c.LocalProgress));
        Assert.All(secondWord, c => Assert.Equal(0f, c.LocalProgress));
    }

    [Fact]
    public void Characters_link_back_to_their_source_and_target_elements()
    {
        var vocab = new[] { "aa", "bb", "xx", "yy" };
        var nav = new Navigator(new Orthographic(vocab, maxEditDistance: 2));
        var lerp = new TextLerp("aa bb", "xx yy", nav);

        var characters = lerp.Sample(0.5f).Characters;
        var firstWord = characters.TakeWhile(c => c.Text != " ").ToList();
        var space = characters.Single(c => c.Text == " ");
        var secondWord = characters.SkipWhile(c => c.Text != " ").Skip(1).ToList();

        Assert.All(firstWord, c => { Assert.Equal(0, c.SourceIndex); Assert.Equal(0, c.TargetIndex); });
        Assert.All(secondWord, c => { Assert.Equal(1, c.SourceIndex); Assert.Equal(1, c.TargetIndex); });
        Assert.Equal(-1, space.SourceIndex); // a joiner belongs to no unit
        Assert.Equal(-1, space.TargetIndex);

        // A disappearing unit keeps its source linkage and has no target.
        var shrinking = new TextLerp("aa bb", "xx", nav);
        var early = shrinking.Sample(0.1f).Characters;
        Assert.Contains(early, c => c.Text != " " && c.SourceIndex >= 0 && c.TargetIndex == -1);
    }

    [Fact]
    public void The_space_between_words_is_an_invented_character()
    {
        var vocab = new[] { "aa", "bb", "xx", "yy" };
        var nav = new Navigator(new Orthographic(vocab, maxEditDistance: 2));
        var lerp = new TextLerp("aa bb", "xx yy", nav);

        var space = lerp.Sample(0.5f).Characters.Single(c => c.Text == " ");
        Assert.Equal(CharacterOrigin.Invented, space.Origin);
    }
}
