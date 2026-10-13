using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Edge cases of the public entry point: unicode beyond the BMP (surrogate pairs,
/// combining marks), empty inputs, and out-of-range progress. Every sampled string
/// must be valid UTF-16 — no lone surrogates, no detached combining marks.
/// </summary>
public class TextLerpEdgeTests
{
    private static Navigator CharNav() => new(Ordinal.Alphabet("en"));

    // ── unicode ──

    [Fact]
    public void Emoji_survive_character_tokenization_whole()
    {
        // 🐱 and 🐶 are surrogate pairs; char-splitting them produces broken halves.
        var lerp = new TextLerp("🐱", "🐶", CharNav());

        Assert.Equal("🐱", lerp.Sample(0f).Text);
        Assert.Equal("🐶", lerp.Sample(1f).Text);
        for (int i = 0; i <= 20; i++)
            AssertValidUtf16(lerp.Sample(i / 20f).Text);
    }

    [Fact]
    public void An_emoji_is_one_character()
    {
        var lerp = new TextLerp("a🐱b", "axb", CharNav());
        Assert.Equal(new[] { "a", "🐱", "b" }, lerp.Sample(0f).Characters.Select(c => c.Text));
        for (int i = 0; i <= 10; i++)
        {
            var r = lerp.Sample(i / 10f);
            AssertValidUtf16(r.Text);
            Assert.Equal(r.Text, string.Concat(r.Characters.Select(c => c.Text))); // the characters spell the text exactly
        }
    }

    [Fact]
    public void Combining_marks_stay_attached_to_their_base()
    {
        // "é" as base + combining acute (two chars, one text element).
        var lerp = new TextLerp("é", "o", CharNav());

        Assert.Equal("é", lerp.Sample(0f).Text);
        Assert.Equal("o", lerp.Sample(1f).Text);
        for (int i = 0; i <= 20; i++)
        {
            var text = lerp.Sample(i / 20f).Text;
            AssertValidUtf16(text);
            // A combining mark may only appear right after its base, never lead.
            Assert.False(text.Length > 0 && char.GetUnicodeCategory(text[0]) ==
                System.Globalization.UnicodeCategory.NonSpacingMark);
        }
    }

    [Fact]
    public void Emoji_in_appearing_words_are_never_cut_mid_pair()
    {
        // Word granularity; the second word appears over progress and is revealed
        // piece by piece — the reveal must not split the surrogate pair.
        var lerp = new TextLerp("hi", "hi 🐱🐶", new Navigator(new Orthographic(new[] { "hi" })));
        for (int i = 0; i <= 40; i++)
            AssertValidUtf16(lerp.Sample(i / 40f).Text);
    }

    // ── empty inputs ──

    [Fact]
    public void Empty_to_empty_is_empty_everywhere()
    {
        var lerp = new TextLerp("", "", CharNav());
        Assert.Equal("", lerp.Sample(0f).Text);
        Assert.Equal("", lerp.Sample(0.5f).Text);
        Assert.Equal("", lerp.Sample(1f).Text);
        Assert.Empty(lerp.Sample(0.5f).Characters);
    }

    [Fact]
    public void Empty_source_appears_and_empty_target_disappears()
    {
        var appear = new TextLerp("", "dog", CharNav());
        Assert.Equal("", appear.Sample(0f).Text);
        Assert.Equal("dog", appear.Sample(1f).Text);

        var vanish = new TextLerp("dog", "", CharNav());
        Assert.Equal("dog", vanish.Sample(0f).Text);
        Assert.Equal("", vanish.Sample(1f).Text);
    }

    [Fact]
    public void Null_inputs_are_treated_as_empty()
    {
        var lerp = new TextLerp(null!, null!, CharNav());
        Assert.Equal("", lerp.Source);
        Assert.Equal("", lerp.Target);
        Assert.Equal("", lerp.Sample(0.5f).Text);
    }

    // ── progress range ──

    [Fact]
    public void Progress_outside_zero_one_clamps()
    {
        var lerp = new TextLerp("cat", "dog", CharNav());

        Assert.Equal(lerp.Sample(0f).Text, lerp.Sample(-1f).Text);
        Assert.Equal(lerp.Sample(1f).Text, lerp.Sample(2f).Text);
        Assert.Equal(0f, lerp.Sample(-1f).Progress);
        Assert.Equal(1f, lerp.Sample(2f).Progress);
    }

    // ── characters outside the ASCII order ──

    [Fact]
    public void Ascii_space_never_calls_distinct_out_of_range_chars_identical()
    {
        var space = Ordinal.Ascii(); // printable ASCII: space..tilde
        Assert.Equal(1f, space.Distance("🐱", "🐶"));
        Assert.Equal(0f, space.Distance("🐱", "🐱"));
        Assert.Equal(1f, space.Distance("é", "è"));
        Assert.Equal(0f, space.Distance("é", "é"));
    }

    private static void AssertValidUtf16(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]))
            {
                Assert.True(i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]),
                    $"lone high surrogate at {i} in \"{text}\"");
                i++;
            }
            else
            {
                Assert.False(char.IsLowSurrogate(text[i]), $"lone low surrogate at {i} in \"{text}\"");
            }
        }
    }
}
