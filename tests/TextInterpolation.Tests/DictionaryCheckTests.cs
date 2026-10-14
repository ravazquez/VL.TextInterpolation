using VL.TextInterpolation.Affinities;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The dictionary check on the real packs (docs/DATA.md): a word stays in a language only if
/// Wiktionary lists it in that language as a word. Names leave every kind of pack — semantic,
/// phonetic and rarity — while ordinary words that are also names stay, and so do months and
/// weekdays, which English capitalizes.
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
}
