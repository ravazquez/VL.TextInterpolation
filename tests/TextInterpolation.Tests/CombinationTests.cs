using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The pieces working TOGETHER (docs/DESIGN.md §6, §5): three spaces mixed in one navigator,
/// behaviors stacked, and a full pipeline — multilingual gradient + behavior + result metadata —
/// in a single lerp.
/// </summary>
public class CombinationTests
{
    private static readonly string[] Vocab = { "cat", "cot", "cog", "dog", "coat", "goat" };

    private static Semantic Meaning()
    {
        var v = new WordVectors();
        v.Add("cat", "en", new[] { 1f, 0f });
        v.Add("cot", "en", new[] { 0.9f, 0.3f });
        v.Add("cog", "en", new[] { 0.6f, 0.6f });
        v.Add("coat", "en", new[] { 0.4f, 0.75f });
        v.Add("goat", "en", new[] { 0.2f, 0.9f });
        v.Add("dog", "en", new[] { 0f, 1f });
        return new Semantic(v, buildIndex: false);
    }

    [Fact]
    public void Three_spaces_blend_into_one_mixed_distance()
    {
        var semantic = Meaning();
        var ortho = new Orthographic(Vocab);
        var visual = new Visual(Vocab);

        var nav = new Navigator(
            new ISpace[] { semantic, ortho, visual }, new[] { 0.5f, 0.3f, 0.2f });

        float expected = 0.5f * semantic.Distance("cat", "dog")
                       + 0.3f * ortho.Distance("cat", "dog")
                       + 0.2f * visual.Distance("cat", "dog");
        Assert.Equal(expected, nav.Distance("cat", "dog"), precision: 4);
    }

    [Theory]
    [InlineData(TravelMode.Walk)]
    [InlineData(TravelMode.Gradient)]
    public void Three_sense_blend_completes_a_journey_in_both_modes(TravelMode mode)
    {
        var nav = new Navigator(
            new ISpace[] { Meaning(), new Orthographic(Vocab), new Visual(Vocab) },
            new[] { 0.5f, 0.3f, 0.2f },
            new NavigatorOptions(Mode: mode));

        var path = nav.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"[{mode}] expected a bridge, got: {string.Join(" → ", path)}");
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Behaviors_stack_in_order_and_keep_the_contract()
    {
        var stack = new IBehavior[] { new Stagger(0.4f), new Wave(0.5f) };

        for (int i = 0; i < 6; i++)
        {
            // Endpoints hold through the stack…
            float at0 = Apply(stack, i, 6, 0f), at1 = Apply(stack, i, 6, 1f);
            Assert.Equal(0f, at0);
            Assert.Equal(1f, at1);

            // …and so does monotonicity.
            float last = -1f;
            for (int s = 0; s <= 20; s++)
            {
                float local = Apply(stack, i, 6, s / 20f);
                Assert.True(local >= last);
                last = local;
            }
        }

        // And the stack genuinely differs from either behavior alone.
        Assert.NotEqual(Apply(stack, 3, 6, 0.5f), new Stagger(0.4f).LocalProgress(3, 6, 0.5f));

        static float Apply(IBehavior[] stack, int i, int n, float p)
        {
            foreach (var b in stack) p = b.LocalProgress(i, n, p);
            return p;
        }
    }

    [Fact]
    public void Full_pipeline_multilingual_gradient_with_typewriter_and_metadata()
    {
        // Two languages in one space…
        var v = new WordVectors();
        v.Add("cold", "en", new[] { 1f, 0f });
        v.Add("fresco", "es", new[] { 0.7071f, 0.7071f });
        v.Add("caliente", "es", new[] { 0f, 1f });
        v.Add("hot", "en", new[] { 0.1f, 0.995f });
        var space = new Semantic(v, buildIndex: false);

        // …a gradient navigator, and a typewriter behavior on a two-word lerp.
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient));
        var lerp = new TextLerp("cold hot", "caliente cold", nav,
            behaviors: new IBehavior[] { new Typewriter() });

        Assert.Equal("cold hot", lerp.Sample(0f).Text);
        Assert.Equal("caliente cold", lerp.Sample(1f).Text);

        // Mid-lerp, everything rides together: characters, per-word languages, typewriter order.
        var mid = lerp.Sample(0.5f);
        Assert.NotNull(mid.Core);
        var langs = mid.Get<LanguageResult>();
        Assert.NotNull(langs);
        Assert.Equal(2, langs!.Words.Count);

        // Typewriter: at 0.5 the FIRST word finished its journey, the second hasn't started.
        Assert.Equal("caliente", langs.Words[0].Word);
        Assert.Equal("hot", langs.Words[1].Word);
        Assert.Equal("es", Assert.Single(langs.Words[0].Languages));
        Assert.Equal("en", Assert.Single(langs.Words[1].Languages));
    }

    [Fact]
    public void A_words_languages_are_the_union_over_every_language_aware_space()
    {
        // Real data: meaning knows English only, sound knows English and French — "pain" is
        // reported in both languages, whichever space the mix lists first.
        RealData.Require(File.Exists(RealData.SemanticPackPath("en")), "en.sempack not built");
        var meaning = Semantic.Load(RealData.SemanticPackPath("en").P1());
        var sound = RealData.LoadPhonetic("en", "fr");
        Assert.Equal(new[] { "en" }, meaning.LanguagesOf("pain")); // precondition

        foreach (var spaces in new[] { new ISpace[] { meaning, sound }, new ISpace[] { sound, meaning } })
        {
            var lerp = new TextLerp("pain", "night", new Navigator(spaces, new[] { 1f, 1f }));
            var words = lerp.Sample(0f).Get<LanguageResult>()!.Words;
            Assert.Equal(new[] { "en", "fr" }, Assert.Single(words).Languages);
        }
    }
}
