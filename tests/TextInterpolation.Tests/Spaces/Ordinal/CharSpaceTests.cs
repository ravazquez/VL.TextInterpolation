using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Character spaces (docs/DESIGN.md §2): Ascii and Alphabet are layouts of characters,
/// navigated by the same engine as word spaces — only the element kind differs.
/// </summary>
public class CharSpaceTests
{
    [Fact]
    public void Char_spaces_declare_character_granularity()
    {
        Assert.Equal(Granularity.Character, new AlphabetSpace().Granularity);
        Assert.Equal(Granularity.Character, new AsciiSpace().Granularity);
    }

    [Fact]
    public void Alphabet_distance_grows_with_separation()
    {
        var s = new AlphabetSpace();
        Assert.Equal(0f, s.Distance("a", "a"));
        Assert.True(s.Distance("a", "b") < s.Distance("a", "z"));
    }

    [Fact]
    public void Lerp_walks_a_letter_through_the_alphabet()
    {
        var lerp = new TextLerp("cat", "cit", new Navigator(new AlphabetSpace()));

        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("cit", lerp.Sample(1f).Text);

        var mid = lerp.Sample(0.5f).Text;
        Assert.Equal(3, mid.Length);
        Assert.StartsWith("c", mid);
        Assert.EndsWith("t", mid);
        Assert.InRange(mid[1], 'a', 'i'); // the middle letter is between a and i
    }

    [Fact]
    public void Lerp_cycles_a_character_through_ascii()
    {
        var lerp = new TextLerp("A", "E", new Navigator(new AsciiSpace()));

        Assert.Equal("A", lerp.Sample(0f).Text);
        Assert.Equal("E", lerp.Sample(1f).Text);

        var mid = lerp.Sample(0.5f).Text;
        Assert.Equal(1, mid.Length);
        Assert.InRange(mid[0], 'A', 'E');
    }
}
