using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The real profanity packs (docs/DATA.md): each language's vulgar words and slurs — a word whose
/// main sense, or every sense, Wiktionary tags vulgar, offensive or a slur — and a navigator that
/// avoids them on real journeys. Real data.
/// </summary>
public class ProfanityPackTests
{
    [Theory]
    [InlineData("en", "shit", "cunt", "wanker")]
    [InlineData("es", "follar", "coño", "mierda")]
    [InlineData("de", "scheiße", "arschloch", "ficken")]
    [InlineData("fr", "merde", "salope", "con")]
    [InlineData("it", "cazzo", "stronzo", "merda")]
    [InlineData("ru", "дерьмо", "блядь", "хуй")]
    [InlineData("pt", "merda", "caralho", "foder")]
    public void Every_language_lists_its_profanity(string language, params string[] profane)
    {
        var profanity = RealData.LoadProfanity(language);
        foreach (var word in profane)
            Assert.True(profanity.IsProfane(word, new[] { language }), $"{word} ({language}) should be profane");
    }

    [Theory]
    [InlineData("en", "cock", "bitch", "ass")]    // main senses: a bird, a dog, a donkey
    [InlineData("it", "casino", "manicomio", "mare")] // casino opens as "brothel": on the allowlist
    [InlineData("es", "con", "parir", "bolsas")]   // con is "with"; parir and bolsas on the allowlist
    [InlineData("fr", "pain", "chat", "mer")]
    public void Words_whose_main_sense_is_innocent_are_not(string language, params string[] innocent)
    {
        var profanity = RealData.LoadProfanity(language);
        foreach (var word in innocent)
            Assert.False(profanity.IsProfane(word, new[] { language }), $"{word} ({language}) should not be profane");
    }

    [Fact]
    public void A_journey_that_would_pass_a_profane_word_takes_another_way()
    {
        var profanity = RealData.LoadProfanity(RealData.Languages);
        var sound = RealData.LoadPhonetic(RealData.Languages);
        var plain = new Navigator(sound);
        var clean = new Navigator(sound, avoid: profanity);

        int passedBefore = 0;
        foreach (var (from, to) in ProfanePairs)
        {
            var before = plain.Travel(Route.Between(from, to));
            var after = clean.Travel(Route.Between(from, to));
            if (before.Skip(1).SkipLast(1).Any(w => profanity.IsProfane(w, plain.LanguagesOf(w)))) passedBefore++;
            Assert.DoesNotContain(after.Skip(1).SkipLast(1), w => profanity.IsProfane(w, clean.LanguagesOf(w)));
            Assert.Equal(from, after[0]);
            Assert.Equal(to, after[^1]);
        }
        Assert.True(passedBefore > 0, "the pairs should pass a profane word without Avoid");
    }

    // Sound journeys across all seven languages that pass a profane word without Avoid.
    private static readonly (string From, string To)[] ProfanePairs =
    {
        ("tag", "nacht"), ("gatto", "cane"), ("doce", "bitter"), // нах, cazzo, pute
    };
}
