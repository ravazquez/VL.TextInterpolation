using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Behaviors (docs/DESIGN.md §5): shape each element's local progress from the global progress.
/// Invariants for every behavior: at 0 nothing has moved, at 1 everything has arrived, and local
/// progress never decreases as global progress increases.
/// </summary>
public class BehaviorTests
{
    private static readonly IBehavior[] All = { new Stagger(), new Wave(), new Typewriter(), new Shuffle() };

    [Fact]
    public void All_behaviors_start_at_zero_and_end_at_one()
    {
        foreach (var b in All)
            for (int i = 0; i < 5; i++)
            {
                Assert.Equal(0f, b.LocalProgress(i, 5, 0f));
                Assert.Equal(1f, b.LocalProgress(i, 5, 1f));
            }
    }

    [Fact]
    public void All_behaviors_are_monotonic_in_progress()
    {
        foreach (var b in All)
            for (int i = 0; i < 5; i++)
            {
                float last = -1f;
                for (int s = 0; s <= 20; s++)
                {
                    float local = b.LocalProgress(i, 5, s / 20f);
                    Assert.True(local >= last, $"{b.GetType().Name} went backwards at element {i}");
                    last = local;
                }
            }
    }

    [Fact]
    public void Typewriter_resolves_strictly_left_to_right()
    {
        var t = new Typewriter();
        // At 40% of a 5-element text: first two elements done, third in flight, rest untouched.
        Assert.Equal(1f, t.LocalProgress(0, 5, 0.4f));
        Assert.Equal(1f, t.LocalProgress(1, 5, 0.4f));
        Assert.InRange(t.LocalProgress(2, 5, 0.45f), 0.01f, 0.99f);
        Assert.Equal(0f, t.LocalProgress(3, 5, 0.4f));
        Assert.Equal(0f, t.LocalProgress(4, 5, 0.4f));
    }

    [Fact]
    public void Stagger_leads_with_earlier_elements()
    {
        var s = new Stagger(0.5f);
        float first = s.LocalProgress(0, 5, 0.5f);
        float last = s.LocalProgress(4, 5, 0.5f);
        Assert.True(first > last, $"expected element 0 ahead of element 4 ({first} vs {last})");
    }

    [Fact]
    public void Stagger_amount_widens_the_spread()
    {
        // Amount 0 = everyone moves together (local == global for all elements).
        var together = new Stagger(0f);
        for (int i = 0; i < 5; i++)
            Assert.Equal(0.5f, together.LocalProgress(i, 5, 0.5f), precision: 5);

        // Larger Amount = larger first-vs-last gap at the same global progress.
        float SpreadAt(float amount)
        {
            var s = new Stagger(amount);
            return s.LocalProgress(0, 5, 0.5f) - s.LocalProgress(4, 5, 0.5f);
        }
        Assert.True(SpreadAt(0.8f) > SpreadAt(0.3f), "Amount should widen the stagger spread");
    }

    [Fact]
    public void Wave_width_controls_the_softness_of_the_front()
    {
        // A narrow wave is a sharp edge: elements are either done or untouched. A wide wave
        // eases everyone gradually, so mid-journey values sit strictly between 0 and 1.
        var sharp = new Wave(0.05f);
        var soft = new Wave(1f);

        int inFlightSharp = 0, inFlightSoft = 0;
        for (int i = 0; i < 8; i++)
        {
            float a = sharp.LocalProgress(i, 8, 0.5f);
            float b = soft.LocalProgress(i, 8, 0.5f);
            if (a is > 0.01f and < 0.99f) inFlightSharp++;
            if (b is > 0.01f and < 0.99f) inFlightSoft++;
        }
        Assert.True(inFlightSoft > inFlightSharp,
            $"wide wave should have more elements easing at once ({inFlightSoft} vs {inFlightSharp})");
    }

    [Fact]
    public void Shuffle_is_reproducible_and_seed_dependent()
    {
        var a1 = new Shuffle(7);
        var a2 = new Shuffle(7);
        var b = new Shuffle(8);

        var order1 = Enumerable.Range(0, 8).Select(i => a1.LocalProgress(i, 8, 0.5f)).ToArray();
        var order2 = Enumerable.Range(0, 8).Select(i => a2.LocalProgress(i, 8, 0.5f)).ToArray();
        var orderB = Enumerable.Range(0, 8).Select(i => b.LocalProgress(i, 8, 0.5f)).ToArray();

        Assert.Equal(order1, order2);        // same seed = same order
        Assert.NotEqual(order1, orderB);     // different seed = different order
    }

    [Fact]
    public void Shuffle_keeps_record_value_equality_after_use()
    {
        var used = new Shuffle(7);
        _ = used.LocalProgress(0, 8, 0.5f); // exercise the permutation cache
        Assert.Equal(new Shuffle(7), used); // equality must not depend on usage
    }

    [Fact]
    public void Shuffle_is_safe_to_sample_from_many_threads()
    {
        var shuffle = new Shuffle(3);
        var expected = Enumerable.Range(0, 32).Select(i => shuffle.LocalProgress(i, 32, 0.5f)).ToArray();

        Parallel.For(0, 200, _ =>
        {
            var got = Enumerable.Range(0, 32).Select(i => shuffle.LocalProgress(i, 32, 0.5f)).ToArray();
            Assert.Equal(expected, got);
        });
    }

    [Fact]
    public void Stacked_behaviors_run_end_to_end_through_a_lerp()
    {
        var vocab = new[] { "aa", "bb", "cc", "xx", "yy", "zz" };
        var nav = new Navigator(new Orthographic(vocab, maxEditDistance: 2));

        var plain = new TextLerp("aa bb cc", "xx yy zz", nav);
        var stacked = new TextLerp("aa bb cc", "xx yy zz", nav,
            behaviors: new IBehavior[] { new Stagger(0.6f), new Wave(0.3f) });

        // The stack keeps the endpoint contract...
        Assert.Equal("aa bb cc", stacked.Sample(0f).Text);
        Assert.Equal("xx yy zz", stacked.Sample(1f).Text);

        // ...and actually shapes the middle (differs from no behaviors somewhere).
        bool differs = false;
        for (int i = 1; i < 20 && !differs; i++)
            differs = stacked.Sample(i / 20f).Text != plain.Sample(i / 20f).Text;
        Assert.True(differs, "a Stagger+Wave stack should change how the middle plays");

        // Per-element local progress stays monotonic under the stack.
        var last = new float[3];
        for (int i = 0; i <= 20; i++)
        {
            var characters = stacked.Sample(i / 20f).Characters;
            var perWord = characters.Where(c => c.Text != " ").Select(c => c.LocalProgress).ToArray();
            // The first character of each word carries that word's local progress.
            for (int w = 0, c = 0; w < 3; w++, c += perWord.Length / 3)
            {
                Assert.True(perWord[c] >= last[w] - 1e-5f, $"word {w} moved backwards");
                last[w] = perWord[c];
            }
        }
    }

    [Fact]
    public void Typewriter_on_a_lerp_changes_the_first_word_first()
    {
        var vocab = new[] { "aa", "bb", "xx", "yy" };
        var nav = new Navigator(new Orthographic(vocab, maxEditDistance: 2));
        var lerp = new TextLerp("aa bb", "xx yy", nav, behaviors: new IBehavior[] { new Typewriter() });

        Assert.Equal("aa bb", lerp.Sample(0f).Text);
        Assert.Equal("xx yy", lerp.Sample(1f).Text);

        // Just after the first element's window: word 1 already resolved, word 2 untouched.
        var mid = lerp.Sample(0.55f).Text.Split(' ');
        Assert.Equal("xx", mid[0]);
        Assert.Equal("bb", mid[1]);
    }
}
