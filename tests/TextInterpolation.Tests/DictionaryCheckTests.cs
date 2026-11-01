using VL.TextInterpolation.Affinities;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The dictionary check on the real packs (docs/DATA.md): a word stays in a language only if
/// Wiktionary — the English edition, or the language's own — lists it in that language as a word
/// or an inflected form. Names leave every kind of pack — semantic, phonetic and rarity — while
/// ordinary words that are also names stay, and so do months and weekdays, which English
/// capitalizes.
/// </summary>
public class DictionaryCheckTests
{
    private static readonly string[] Names = { "quinn", "judah", "michael", "london", "sarah" };
    private static readonly string[] WordsThatAreAlsoNames = { "rose", "will", "grace", "april", "monday" };

    [Fact]
    public void Names_leave_every_english_pack()
    {
        var meaning = new HashSet<string>(RealData.LoadSemantic("en").Elements);
        var sound = new HashSet<string>(RealData.LoadPhonetic("en").Elements);
        RealData.Require(File.Exists(RealData.RarityPackPath("en")), "en rarity pack not built");
        var rarity = Rarity.Load(RealData.RarityPackPath("en").P1(), value: 0f);

        foreach (var name in Names)
        {
            Assert.DoesNotContain(name, meaning);
            Assert.DoesNotContain(name, sound);
            Assert.Equal(1f, rarity.Penalty(name, Array.Empty<string>())); // ranked nowhere
        }
        foreach (var word in WordsThatAreAlsoNames)
        {
            Assert.Contains(word, meaning);
            Assert.Contains(word, sound);
            Assert.True(rarity.Penalty(word, Array.Empty<string>()) < 1f, $"'{word}' should be ranked");
        }
    }

    public static IEnumerable<object[]> NamesBehindWords => new[]
    {
        new object[] { "en", new[] { "john", "tom", "mike", "henry" }, new[] { "jack", "frank", "bill", "christmas", "english", "august" } },
        new object[] { "es", new[] { "jorge", "fernando", "carmen" }, new[] { "moreno", "rosa", "blanco", "león" } },
        new object[] { "fr", new[] { "guillaume", "olivier", "catherine" }, new[] { "pierre", "rose", "blanc" } },
        new object[] { "it", new[] { "francesco", "luigi", "lucia" }, new[] { "bianco", "leone" } },
        new object[] { "ru", new[] { "максим", "евгений" }, new[] { "вера", "роза", "надежда" } },
        new object[] { "pt", new[] { "joão", "francisco", "juliana" }, new[] { "machado", "rosa" } },
    };

    [Theory]
    [MemberData(nameof(NamesBehindWords))]
    public void Names_behind_a_dictionary_word_leave_by_how_text_writes_them(string lang, string[] names, string[] words)
    {
        // Wiktionary has john (a toilet), tom (a male cat), henry (a unit of inductance), but
        // running text writes them capitalized almost always: they are names. Words that are
        // also names stay — they have a lowercase life of their own (jack, frank, Portuguese machado,
        // an axe) or a capitalized spelling that is a word in its own right (Christmas, English,
        // August). German, which capitalizes every noun, is not checked this way.
        var meaning = new HashSet<string>(RealData.LoadSemantic(lang).Elements);
        var sound = new HashSet<string>(RealData.LoadPhonetic(lang).Elements);
        foreach (var name in names)
        {
            Assert.DoesNotContain(name, meaning);
            Assert.DoesNotContain(name, sound);
        }
        foreach (var word in words)
        {
            Assert.Contains(word, meaning);
            Assert.Contains(word, sound);
        }
    }

    public static IEnumerable<object[]> Languages => RealData.Languages.Select(l => new object[] { l });

    [Theory]
    [MemberData(nameof(Languages))]
    public void Words_on_the_allowlist_stay_whatever_the_checks_say(string lang)
    {
        // News writes Рождество (Christmas) and China capitalized, so the capitalization check
        // takes them for names; the language's allowlist keeps them. Every word on it is ranked.
        var allowlist = Path.GetFullPath(Path.Combine(RealData.Processed, "..", "..", "..",
            "tools", "PackBuilder", "allowlists", $"{lang}.txt"));
        Assert.True(File.Exists(allowlist), $"no allowlist at {allowlist}");
        RealData.Require(File.Exists(RealData.RarityPackPath(lang)), $"{lang} rarity pack not built");
        var rarity = Rarity.Load(RealData.RarityPackPath(lang).P1(), value: 0f);
        foreach (var word in File.ReadLines(allowlist).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')))
            Assert.True(rarity.Penalty(word, Array.Empty<string>()) < 1f, $"'{word}' is on the {lang} allowlist but not ranked");

        if (lang == "ru") Assert.Contains("рождество", RealData.LoadPhonetic("ru").Elements);
        if (lang == "en") Assert.Contains("china", RealData.LoadPhonetic("en").Elements);
    }

    [Fact]
    public void Another_languages_words_leave_a_language()
    {
        // Subtitles put Spanish lines in English films and English lines in German ones.
        Assert.DoesNotContain("caliente", RealData.LoadSemantic("en").Elements);
        Assert.Equal(new[] { "es" }, RealData.LoadSemantic("en", "es").LanguagesOf("caliente"));
        Assert.DoesNotContain("the", RealData.LoadSemantic("de").Elements);
    }

    [Fact]
    public void A_languages_own_edition_brings_back_the_words_the_english_one_misses()
    {
        var german = new HashSet<string>(RealData.LoadSemantic("de").Elements);
        foreach (var compound in new[] { "entziehungskur", "hausbesitzer", "ersatzschlüssel" })
            Assert.Contains(compound, german);
        var portuguese = new HashSet<string>(RealData.LoadSemantic("pt").Elements);
        foreach (var word in new[] { "clandestinidade", "despedimento", "incorrigível" })
            Assert.Contains(word, portuguese);
    }

    [Fact]
    public void Names_a_native_edition_files_as_nouns_stay_out()
    {
        // The Russian edition files Джон and Сара as plain nouns; the English edition knows them
        // as names and decides. The French edition's "the" (a colloquial anglicism) is English.
        var russian = new HashSet<string>(RealData.LoadSemantic("ru").Elements);
        foreach (var name in new[] { "джон", "майкл", "сара", "джейн" })
            Assert.DoesNotContain(name, russian);
        Assert.DoesNotContain("the", RealData.LoadSemantic("fr").Elements);
    }

    [Fact]
    public void Abbreviations_and_pronunciation_spellings_are_no_words_but_contractions_are()
    {
        // FBI, DAT and IGT are acronyms, dat and goin pronunciation spellings — no words. German im
        // (in dem), Spanish muy and Italian buon are shortened words, though Wiktionary tags them
        // as abbreviations too; and halt or talento are everyday words, whatever "obsolete" tags
        // the extract puts on them.
        var english = new HashSet<string>(RealData.LoadSemantic("en").Elements);
        foreach (var notWord in new[] { "fbi", "dvd", "dat", "igt", "goin" })
            Assert.DoesNotContain(notWord, english);
        Assert.Contains("halt", english);

        Assert.Contains("im", RealData.LoadSemantic("de").Elements);
        Assert.Contains("muy", RealData.LoadSemantic("es").Elements);
        var italian = new HashSet<string>(RealData.LoadSemantic("it").Elements);
        Assert.Contains("buon", italian);
        Assert.Contains("talento", italian);
    }

    [Fact]
    public void Only_an_ordinary_entry_makes_a_word()
    {
        // The English edition has entries for names, brands and places (Chicago, George, Toyota,
        // the Yao people), letters (ze, the Cyrillic З), nonstandard spellings (ze for "the") and
        // dialect words (lait, hud): none is a word, in meaning or in sound. Nationalities (Dane),
        // literary words (thy), clippings (sis) and rare real words (gauss, fief) are, and so is
        // chardonnay, filed only as a lowercase spelling of Chardonnay, the grape; what still reads
        // as no word goes by the blocklist (des, co, ne, fifi; et and yous, from tables of forms),
        // and trig, which the extract tags dialectal, stays by the allowlist.
        var meaning = new HashSet<string>(RealData.LoadSemantic("en").Elements);
        var sound = new HashSet<string>(RealData.LoadPhonetic("en").Elements);
        foreach (var notWord in new[] { "chicago", "george", "toyota", "yao", "ze", "lait", "hud", "oughta", "des", "co", "ne", "fifi", "et", "yous" })
        {
            Assert.DoesNotContain(notWord, meaning);
            Assert.DoesNotContain(notWord, sound);
        }
        foreach (var word in new[] { "dane", "thy", "sis", "gauss", "fief", "christmas", "english", "monday", "hey", "chardonnay", "trig" })
            Assert.Contains(word, meaning);

        // In other languages only names and letters go (the English edition's tags on them are
        // not reliable enough for more): Spanish ele (the letter L) and Valium; mapa stays.
        var spanish = new HashSet<string>(RealData.LoadSemantic("es").Elements);
        Assert.DoesNotContain("ele", spanish);
        Assert.DoesNotContain("valium", spanish);
        Assert.Contains("mapa", new HashSet<string>(RealData.LoadSemantic("pt").Elements));
    }

    public static IEnumerable<object[]> WordsThatAreAlsoForms => new[]
    {
        // Each is also an inflected form of another word — Italian rosa of rodere (to gnaw),
        // triste of tristo, tardi of tardo; French souris of sourire (I smile); Spanish mojado of
        // mojar — and a word with a meaning of its own: a rose, sad, late, a mouse, wet.
        new object[] { "it", new[] { "rosa", "triste", "tardi" } },
        new object[] { "fr", new[] { "souris" } },
        new object[] { "es", new[] { "mojado" } },
    };

    [Theory]
    [MemberData(nameof(WordsThatAreAlsoForms))]
    public void A_word_that_is_also_a_form_of_another_stays_when_it_means_something_of_its_own(string lang, string[] words)
    {
        var meaning = new HashSet<string>(RealData.LoadSemantic(lang).Elements);
        var sound = new HashSet<string>(RealData.LoadPhonetic(lang).Elements);
        foreach (var word in words)
        {
            Assert.Contains(word, meaning);
            Assert.Contains(word, sound);
        }
    }

    [Fact]
    public void Words_the_dictionary_knows_only_as_forms_of_another_leave()
    {
        // children is only the plural of child; Spanish quererlo, esperarla only querer, esperar
        // with a pronoun attached.
        Assert.DoesNotContain("children", RealData.LoadSemantic("en").Elements);
        var spanish = new HashSet<string>(RealData.LoadSemantic("es").Elements);
        foreach (var form in new[] { "quererlo", "esperarla" })
            Assert.DoesNotContain(form, spanish);
    }

    [Fact]
    public void German_meaning_keeps_its_eszett()
    {
        // The meaning source writes ß as ss; the pack spells German as German is written.
        var german = new HashSet<string>(RealData.LoadSemantic("de").Elements);
        foreach (var word in new[] { "heiß", "weiß", "groß", "süß" })
            Assert.Contains(word, german);
        Assert.DoesNotContain("heiss", german);
    }

    [Fact]
    public void Inflected_forms_are_ranked()
    {
        // A text's words are ranked as written: Russian хорошего, маленькая are forms of
        // хороший, маленький, listed in the editions' inflection tables.
        RealData.Require(File.Exists(RealData.RarityPackPath("ru")), "ru rarity pack not built");
        var rarity = Rarity.Load(RealData.RarityPackPath("ru").P1(), value: 0f);
        foreach (var form in new[] { "хорошего", "маленькая", "единственная" })
            Assert.True(rarity.Penalty(form, Array.Empty<string>()) < 1f, $"'{form}' should be ranked");
    }
}
