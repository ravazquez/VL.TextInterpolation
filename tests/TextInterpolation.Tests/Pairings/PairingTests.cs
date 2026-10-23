using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Pairings;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The pairings (docs/DESIGN.md §7): Ordered (the default) pairs each word with the word in its
/// place and keeps shared words still; Positional never shifts; Closest lines up similar words by
/// the navigator's distance. Every pairing keeps order and turns count mismatches into appearing
/// and disappearing units. The navigator spells over the real English vocabulary.
/// </summary>
public class PairingTests
{
    private static Navigator Spelling() => new(RealData.Orthographic("en"));

    private static string[] Words(string text) => text.Split(' ');

    private static string Show(IReadOnlyList<Pair> pairs) => string.Join("  ", pairs.Select(t =>
        t.State switch { PairState.Travels => $"{t.Source}→{t.Target}", PairState.Appears => $"+{t.Target}", _ => $"-{t.Source}" }));

    public static IEnumerable<object[]> Pairings =>
        new IPairing[] { new Ordered(), new Positional(), new Closest() }.Select(p => new object[] { p });

    [Theory]
    [MemberData(nameof(Pairings))]
    public void Every_pairing_keeps_order_and_turns_extra_words_into_appearing_ones(IPairing pairing)
    {
        var pairs = pairing.Pair(Words("the cat"), Words("the big cat"), Spelling());

        Assert.Equal("the=the  +big  cat=cat".Replace("=", "→"), Show(pairs));
        Assert.Equal(new[] { 0, -1, 1 }, pairs.Select(t => t.SourceIndex));
        Assert.Equal(new[] { 0, 1, 2 }, pairs.Select(t => t.TargetIndex));
    }

    [Theory]
    [MemberData(nameof(Pairings))]
    public void A_removed_word_disappears(IPairing pairing)
    {
        var pairs = pairing.Pair(Words("the old cat"), Words("the cat"), Spelling());
        Assert.Equal("the→the  -old  cat→cat", Show(pairs));
    }

    [Fact]
    public void Ordered_pairs_words_in_place_when_they_share_nothing()
    {
        // By spelling, dark is near warm and night near bright — Ordered does not care.
        var pairs = new Ordered().Pair(Words("cold dark night"), Words("warm bright day"), Spelling());
        Assert.Equal("cold→warm  dark→bright  night→day", Show(pairs));
    }

    [Fact]
    public void Ordered_keeps_shared_words_still()
    {
        var pairs = new Ordered().Pair(Words("the cat sat"), Words("cat sat down"), Spelling());
        Assert.Equal("-the  cat→cat  sat→sat  +down", Show(pairs));
    }

    [Fact]
    public void One_shared_word_alone_does_not_shift_its_neighbors()
    {
        var pairs = new Ordered().Pair(Words("a cat sat"), Words("cat on mats"), Spelling());
        Assert.Equal("a→cat  cat→on  sat→mats", Show(pairs));
    }

    [Fact]
    public void Positional_never_makes_a_word_appear_or_disappear_between_equal_counts()
    {
        var pairs = new Positional().Pair(Words("the cat sat"), Words("cat sat down"), Spelling());
        Assert.Equal("the→cat  cat→sat  sat→down", Show(pairs));
    }

    [Fact]
    public void Positional_lines_up_shared_words_when_the_counts_differ()
    {
        var pairs = new Positional().Pair(Words("the cat sat down"), Words("a cat sat"), Spelling());
        Assert.Equal("the→a  cat→cat  sat→sat  -down", Show(pairs));
    }

    [Fact]
    public void Closest_lines_up_similar_words()
    {
        var pairs = new Closest().Pair(Words("cold dark night"), Words("warm bright day"), Spelling());
        Assert.Equal("-cold  dark→warm  night→bright  +day", Show(pairs));
    }

    [Fact]
    public void A_lerp_between_equal_counts_never_hides_a_word_by_default()
    {
        var lerp = new TextLerp("cold dark night", "warm bright day", Spelling());
        for (int i = 0; i <= 20; i++)
        {
            var words = lerp.Sample(i / 20f).Text.Split(' ');
            Assert.Equal(3, words.Length);
        }
        var closest = new TextLerp("cold dark night", "warm bright day", Spelling(), pairing: new Closest());
        Assert.Contains(Enumerable.Range(0, 21), i => closest.Sample(i / 20f).Text.Split(' ').Length != 3);
    }
}
