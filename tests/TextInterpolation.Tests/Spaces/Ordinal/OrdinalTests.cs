using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Ordinal (docs/DESIGN.md §2): characters laid out along an order — a language's alphabet, the
/// ASCII table, the Unicode table or any sequence — navigated by the same engine as word spaces.
/// </summary>
public class OrdinalTests
{
    public static IEnumerable<object[]> Languages => RealData.Languages.Select(l => new object[] { l });

    [Fact]
    public void Ordinal_spaces_declare_character_granularity()
    {
        Assert.Equal(Granularity.Character, Ordinal.Alphabet("en").Granularity);
        Assert.Equal(Granularity.Character, Ordinal.Ascii().Granularity);
        Assert.Equal(Granularity.Character, Ordinal.Unicode('a', 'z').Granularity);
        Assert.Equal(Granularity.Character, Ordinal.Sequence("abc").Granularity);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_language_has_its_alphabet(string language)
    {
        var alphabet = Ordinal.Alphabet(language);
        var first = language == "ru" ? "а" : "a";
        Assert.Equal(0f, alphabet.Distance(first, first));
        Assert.NotEmpty(alphabet.Propose(first, 3));
    }

    [Fact]
    public void There_is_no_default_alphabet()
    {
        Assert.Throws<ArgumentException>(() => Ordinal.Alphabet("xx"));
        Assert.Throws<ArgumentException>(() => Ordinal.Alphabet(""));
    }

    [Fact]
    public void Alphabet_distance_grows_with_separation()
    {
        var english = Ordinal.Alphabet("en");
        Assert.Equal(0f, english.Distance("a", "a"));
        Assert.True(english.Distance("a", "b") < english.Distance("a", "z"));
        Assert.Equal(1f, english.Distance("a", "z"));
    }

    [Fact]
    public void A_marked_letter_is_one_step_from_its_base()
    {
        var spanish = Ordinal.Alphabet("es");
        Assert.Equal(spanish.Distance("n", "o") , spanish.Distance("n", "ñ") * 2, 5); // ñ sits between n and o
        Assert.Contains("ñ", spanish.Propose("n", 2));
        Assert.Contains("ä", Ordinal.Alphabet("de").Propose("a", 2));
        Assert.Contains("é", Ordinal.Alphabet("fr").Propose("e", 2));

        var russian = Ordinal.Alphabet("ru");
        Assert.Contains("ё", russian.Propose("е", 2));
        Assert.Equal(1f, russian.Distance("а", "я")); // the whole alphabet apart
    }

    [Fact]
    public void Alphabets_share_a_position_across_case_and_keep_the_case_they_start_with()
    {
        var english = Ordinal.Alphabet("en");
        Assert.Equal(0f, english.Distance("A", "a"));
        Assert.Equal(new[] { "D", "B" }, english.Propose("C", 2));
        Assert.Equal(new[] { "d", "b" }, english.Propose("c", 2));
    }

    [Fact]
    public void A_journey_along_an_alphabet_keeps_the_case_it_starts_and_ends_with()
    {
        var english = new Navigator(Ordinal.Alphabet("en"));
        Assert.Equal("CDEFG", string.Concat(english.Travel(Route.Between("C", "G"))));
        Assert.Equal("cdefg", string.Concat(english.Travel(Route.Between("c", "g"))));

        // From small to capital, the case changes on the way.
        var changing = english.Travel(Route.Between("c", "K"));
        Assert.Equal("cdefghijk", string.Concat(changing).ToLowerInvariant());
        Assert.Equal("d", changing[1]);
        Assert.Equal("J", changing[^2]);
    }

    [Fact]
    public void A_character_outside_the_order_stays_put()
    {
        var english = Ordinal.Alphabet("en");
        Assert.Empty(english.Propose("ñ", 3));
        Assert.Empty(english.Propose("7", 3));
        Assert.Equal(1f, english.Distance("ñ", "n"));
        Assert.Equal(0f, english.Distance("ñ", "ñ"));
    }

    [Fact]
    public void Unicode_follows_code_order_and_keeps_case_apart()
    {
        var lower = Ordinal.Unicode('a', 'z');
        Assert.Equal(new[] { "n", "l" }, lower.Propose("m", 2));
        Assert.Equal(1f, lower.Distance("a", "A")); // 'A' is outside a..z
        Assert.Equal(lower.Distance("a", "b"), Ordinal.Unicode('z', 'a').Distance("a", "b")); // order of the bounds doesn't matter
    }

    [Fact]
    public void A_sequence_is_any_order_you_give()
    {
        var drum = Ordinal.Sequence("ABC123");
        Assert.Equal(1f, drum.Distance("A", "3"));
        Assert.Equal(0.2f, drum.Distance("A", "B"), 5);
        Assert.Equal(new[] { "1", "B" }, drum.Propose("C", 2));
        Assert.Throws<ArgumentException>(() => Ordinal.Sequence("ABA"));
        Assert.Throws<ArgumentException>(() => Ordinal.Sequence(""));
    }

    [Fact]
    public void An_order_that_wraps_is_a_wheel_that_only_turns_forward()
    {
        var drum = Ordinal.Sequence("ABC123", wraps: true);
        Assert.True(drum.Wraps);
        Assert.False(Ordinal.Sequence("ABC123").Wraps);
        // Distance is how far ahead the other character lies: B is one step on from A, A all the
        // way round from B.
        Assert.Equal(0.2f, drum.Distance("A", "B"), 5);
        Assert.Equal(1f, drum.Distance("B", "A"), 5);
        Assert.Equal(0.2f, drum.Distance("3", "A"), 5);
        Assert.Equal(new[] { "1", "2", "3", "A" }, drum.Propose("C", 4));
    }

    [Fact]
    public void A_journey_round_a_wheel_goes_forward_one_character_a_step()
    {
        // The departure board's drum: T → B goes on past Z, the digits and the space, as a real
        // drum turns; 1 → 0 takes nearly a full turn. Without wrapping, both go the short way back.
        const string board = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:";
        var wheel = new Navigator(Ordinal.Sequence(board, wraps: true));
        Assert.Equal("TUVWXYZ0123456789: AB", string.Concat(wheel.Travel(Route.Between("T", "B"))));
        Assert.Equal(board.Length, wheel.Travel(Route.Between("1", "0")).Count); // 37 flips
        Assert.Equal("BCDEFGHIJKLMNOPQRST", string.Concat(wheel.Travel(Route.Between("B", "T"))));

        var straight = new Navigator(Ordinal.Sequence(board));
        Assert.Equal("TSRQPONMLKJIHGFEDCB", string.Concat(straight.Travel(Route.Between("T", "B"))));
        Assert.Equal("10", string.Concat(straight.Travel(Route.Between("1", "0"))));
    }

    [Fact]
    public void Every_order_can_wrap()
    {
        Assert.Equal("yzab", string.Concat(new Navigator(Ordinal.Alphabet("en", wraps: true)).Travel(Route.Between("y", "b"))));
        Assert.Equal("}~ !", string.Concat(new Navigator(Ordinal.Ascii(wraps: true)).Travel(Route.Between("}", "!"))));
        Assert.Equal("yza", string.Concat(new Navigator(Ordinal.Unicode('a', 'z', wraps: true)).Travel(Route.Between("y", "a"))));
    }

    [Fact]
    public void Lerp_walks_a_letter_through_the_alphabet()
    {
        var lerp = new TextLerp("cat", "cit", new Navigator(Ordinal.Alphabet("en")));

        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("cit", lerp.Sample(1f).Text);

        var mid = lerp.Sample(0.5f).Text;
        Assert.Equal(3, mid.Length);
        Assert.StartsWith("c", mid);
        Assert.EndsWith("t", mid);
        Assert.InRange(mid[1], 'a', 'i'); // the middle letter is between a and i
    }

    [Fact]
    public void Lerp_walks_a_russian_letter_through_its_alphabet()
    {
        const string Russian = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
        var lerp = new TextLerp("кот", "кит", new Navigator(Ordinal.Alphabet("ru")));

        Assert.Equal("кот", lerp.Sample(0f).Text);
        Assert.Equal("кит", lerp.Sample(1f).Text);
        var middle = lerp.Sample(0.5f).Text[1];
        Assert.InRange(Russian.IndexOf(middle), Russian.IndexOf('и'), Russian.IndexOf('о')); // between и and о
    }

    [Fact]
    public void Lerp_cycles_a_character_through_ascii()
    {
        var lerp = new TextLerp("A", "E", new Navigator(Ordinal.Ascii()));

        Assert.Equal("A", lerp.Sample(0f).Text);
        Assert.Equal("E", lerp.Sample(1f).Text);

        var mid = lerp.Sample(0.5f).Text;
        Assert.Equal(1, mid.Length);
        Assert.InRange(mid[0], 'A', 'E');
    }
}
