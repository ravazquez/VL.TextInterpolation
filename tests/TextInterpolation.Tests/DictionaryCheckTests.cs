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
