using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Structural alignment (docs/DESIGN.md §7): blocks (paragraphs separated by blank lines) and
/// lines are aligned as units of their own level — count mismatches appear/disappear whole
/// lines/blocks — and punctuation rides its word as decoration. Works at both granularities.
/// </summary>
public class StructureTests
{
    private static readonly string[] Ladder =
    {
        "aa", "ab", "bb", "xx", "xy", "yy", "cc", "cd", "dd", "zz", "zw", "ww",
        "cat", "cot", "cog", "dog", "the",
    };

    private static Navigator WordNav() => new(new OrthographicSpace(Ladder, maxEditDistance: 2));
    private static Navigator CharNav() => new(new AlphabetSpace());

    // ── lines & blocks ──

    [Fact]
    public void Line_structure_survives_a_word_lerp()
    {
        var lerp = new TextLerp("aa bb\ncc dd", "xx yy\nzz ww", WordNav());

        Assert.Equal("aa bb\ncc dd", lerp.Sample(0f).Text);
        Assert.Equal("xx yy\nzz ww", lerp.Sample(1f).Text);
        for (int i = 0; i <= 20; i++)
        {
            var lines = lerp.Sample(i / 20f).Text.Split('\n');
            Assert.Equal(2, lines.Length); // both texts have 2 lines: structure is stable
            Assert.All(lines, l => Assert.NotEqual("", l));
        }
    }

    [Fact]
    public void Five_lines_two_blocks_versus_one_block()
    {
        // The user's case: 2 lines + blank + 2 lines (two blocks) vs a single block.
        var source = "aa bb\ncc dd\n\nthe cat\nthe dog";
        var target = "xx yy";
        var lerp = new TextLerp(source, target, WordNav());

        Assert.Equal(source, lerp.Sample(0f).Text);
        Assert.Equal(target, lerp.Sample(1f).Text);

        // The block count travels from 2 to 1 without ever inventing new blank lines.
        int Blocks(string t) => t.Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Length;
        Assert.Equal(2, Blocks(lerp.Sample(0f).Text));
        Assert.Equal(1, Blocks(lerp.Sample(1f).Text));
        for (int i = 0; i <= 40; i++)
            Assert.InRange(Blocks(lerp.Sample(i / 40f).Text), 1, 2);
    }

    [Fact]
    public void Extra_lines_appear_and_disappear_as_lines()
    {
        var lerp = new TextLerp("aa bb", "aa bb\ncc dd", WordNav());

        Assert.Equal("aa bb", lerp.Sample(0f).Text);
        Assert.Equal("aa bb\ncc dd", lerp.Sample(1f).Text);
        // Early on the second line does not exist at all — no stray newline.
        Assert.DoesNotContain('\n', lerp.Sample(0.2f).Text);
        // Late, it is fully there.
        Assert.Contains('\n', lerp.Sample(0.9f).Text);
    }

    [Fact]
    public void Block_break_can_heal_into_one_block()
    {
        // Same lines, but the source splits them into two blocks; the target joins them.
        var lerp = new TextLerp("aa bb\n\ncc dd", "aa bb\ncc dd", WordNav());

        Assert.Equal("aa bb\n\ncc dd", lerp.Sample(0f).Text);
        Assert.Equal("aa bb\ncc dd", lerp.Sample(1f).Text);
    }

    [Fact]
    public void Character_granularity_keeps_lines_too()
    {
        var lerp = new TextLerp("ab\ncd", "xy\nzw", CharNav());

        Assert.Equal("ab\ncd", lerp.Sample(0f).Text);
        Assert.Equal("xy\nzw", lerp.Sample(1f).Text);
        for (int i = 0; i <= 20; i++)
            Assert.Equal(2, lerp.Sample(i / 20f).Text.Split('\n').Length);
    }

    [Fact]
    public void Crlf_and_cr_line_endings_are_normalised()
    {
        var lerp = new TextLerp("aa bb\r\ncc dd", "xx yy\rzz ww", WordNav());
        Assert.Equal("aa bb\ncc dd", lerp.Sample(0f).Text);
        Assert.Equal("xx yy\nzz ww", lerp.Sample(1f).Text);
    }

    // ── punctuation as decoration ──

    [Fact]
    public void Punctuation_rides_the_word_and_the_core_journeys()
    {
        var lerp = new TextLerp("cat,", "dog!", WordNav());

        Assert.Equal("cat,", lerp.Sample(0f).Text);
        Assert.Equal("dog!", lerp.Sample(1f).Text);

        // Mid-journey the core is a real ladder word and the decoration is one of the two.
        bool sawInBetween = false;
        for (int i = 1; i < 20; i++)
        {
            var text = lerp.Sample(i / 20f).Text;
            char last = text[^1];
            Assert.True(last is ',' or '!', $"unexpected decoration in '{text}'");
            var word = text[..^1];
            Assert.Contains(word, Ladder);
            if (word != "cat" && word != "dog") sawInBetween = true;
        }
        Assert.True(sawInBetween, "the decorated word should still journey through the ladder");
    }

    [Fact]
    public void Punctuated_and_bare_forms_of_the_same_word_pair_up()
    {
        // "cat," must align with "cat" (cores match) — not disappear+appear.
        var lerp = new TextLerp("the cat,", "the cat", WordNav());
        for (int i = 0; i <= 20; i++)
        {
            var words = lerp.Sample(i / 20f).Text.Split(' ');
            Assert.Equal(2, words.Length);
            Assert.StartsWith("cat", words[1]); // always the same word, at most the comma differs
        }
    }

    [Fact]
    public void Word_internal_marks_stay_in_the_core()
    {
        Assert.Equal(("", "I'm", ""), VL.TextInterpolation.Alignment.TextStructure.SplitDecoration("I'm"));
        Assert.Equal(("", "well-known", ""), VL.TextInterpolation.Alignment.TextStructure.SplitDecoration("well-known"));
        Assert.Equal(("“", "hello", "!”"), VL.TextInterpolation.Alignment.TextStructure.SplitDecoration("“hello!”"));
        Assert.Equal(("", "—", ""), VL.TextInterpolation.Alignment.TextStructure.SplitDecoration("—")); // all decoration → own core
        Assert.Equal(("(", "café", ")"), VL.TextInterpolation.Alignment.TextStructure.SplitDecoration("(café)")); // combining mark stays
    }

    [Fact]
    public void A_disappearing_multiline_block_never_leaves_a_bare_newline()
    {
        // The source's second block (two lines!) must vanish; while it hides char by char,
        // its reveal can land exactly on the internal newline — which must never stack with
        // the structural block separator into \n\n\n.
        var lerp = new TextLerp("aa bb\n\ncc dd\nthe cat", "xx yy", WordNav());

        for (int i = 0; i <= 200; i++)
        {
            var r = lerp.Sample(i / 200f);
            Assert.DoesNotContain("\n\n\n", r.Text);
            Assert.Equal(r.Text.Length, r.Core!.Cells.Count);
            Assert.False(r.Text.EndsWith('\n'), $"trailing newline at {i / 200f:F3}: '{r.Text}'");
        }
        Assert.Equal("aa bb\n\ncc dd\nthe cat", lerp.Sample(0f).Text);
        Assert.Equal("xx yy", lerp.Sample(1f).Text);
    }

    // ── whole-text sanity ──

    [Fact]
    public void A_small_poem_lerps_without_losing_its_shape()
    {
        var source = "the cat, the cat\nthe dog\n\nthe cog";
        var target = "the dog!\n\nthe cat\nthe cot";
        var lerp = new TextLerp(source, target, WordNav());

        Assert.Equal(source, lerp.Sample(0f).Text);
        Assert.Equal(target, lerp.Sample(1f).Text);
        for (int i = 0; i <= 40; i++)
        {
            var r = lerp.Sample(i / 40f);
            Assert.Equal(r.Text.Length, r.Core!.Cells.Count); // cells stay 1:1 with the text
            Assert.DoesNotContain("\n\n\n", r.Text);          // never more than one blank line
            Assert.False(r.Text.StartsWith('\n'));
            Assert.False(r.Text.EndsWith('\n'));
        }
    }
}
