using System.Diagnostics;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The (Async) nodes, driven the way vvvv drives them: one Update per frame. They never make a
/// frame wait, hand each result over on exactly one frame, keep the last result while the next
/// one is on its way, and show a failure the way the synchronous node would. Real data. Timed,
/// so they run alone.
/// </summary>
[Collection(nameof(Timing))]
public class AsyncNodeTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    [Fact]
    public void Load_Async_hands_over_the_space_once_without_making_a_frame_wait()
    {
        var node = new PhoneticLoadAsync();
        var paths = new[] { new VLPath(RealData.PhoneticPackPath("en")) };

        var frame = Stopwatch.StartNew();
        node.Update(paths, null, out var output, out var inProgress, out var completed);
        Assert.True(frame.ElapsedMilliseconds < 50, $"the first frame took {frame.ElapsedMilliseconds} ms");
        Assert.True(inProgress);
        Assert.Null(output);
        Assert.False(completed);

        int completions = 0;
        var clock = Stopwatch.StartNew();
        while (output is null && clock.Elapsed < Patience)
        {
            Thread.Sleep(5);
            node.Update(paths, null, out output, out inProgress, out completed);
            if (completed) completions++;
        }
        Assert.NotNull(output);
        Assert.Equal(1, completions);
        Assert.False(inProgress);
        Assert.Equal(RealData.LoadPhonetic("en").Elements.Count, output!.Elements.Count);

        // Same inputs, later frames: nothing loads again, the same space stays.
        node.Update(paths, null, out var again, out inProgress, out completed);
        Assert.Same(output, again);
        Assert.False(inProgress);
        Assert.False(completed);
    }

    [Fact]
    public void Load_Async_given_nothing_waits_and_loads_once_it_gets_something()
    {
        var node = new PhoneticLoadAsync();
        var nothing = Array.Empty<VLPath>();
        for (int frame = 0; frame < 3; frame++)
        {
            node.Update(nothing, null, out var waiting, out var busy, out var done);
            Assert.Null(waiting);
            Assert.False(busy);
            Assert.False(done);
        }

        var paths = new[] { new VLPath(RealData.PhoneticPackPath("en")) };
        var loaded = UntilCompleted((out Phonetic? o, out bool p, out bool c) => node.Update(paths, null, out o, out p, out c));
        Assert.NotNull(loaded);

        // Given nothing again, it waits with what it has.
        node.Update(nothing, null, out var kept, out var inProgress, out var completed);
        Assert.Same(loaded, kept);
        Assert.False(inProgress);
        Assert.False(completed);
    }

    [Fact]
    public void Semantic_Load_Async_given_nothing_waits()
    {
        var node = new SemanticLoadAsync();
        node.Update(Array.Empty<VLPath>(), null, out var output, out var inProgress, out var completed);
        Assert.Null(output);
        Assert.False(inProgress);
        Assert.False(completed);
    }

    [Fact]
    public void Load_Async_keeps_the_last_space_while_the_next_one_loads()
    {
        var node = new SemanticLoadAsync();
        var english = new[] { new VLPath(RealData.SemanticPackPath("en")) };
        var first = UntilCompleted((out Semantic? o, out bool p, out bool c) => node.Update(english, null, out o, out p, out c));

        var both = new[] { new VLPath(RealData.SemanticPackPath("en")), new VLPath(RealData.SemanticPackPath("es")) };
        node.Update(both, null, out var meanwhile, out var inProgress, out _);
        Assert.True(inProgress);
        Assert.Same(first, meanwhile);

        var second = UntilCompleted((out Semantic? o, out bool p, out bool c) => node.Update(both, null, out o, out p, out c));
        Assert.Contains("es", second.LanguagesOf("casa"));
    }

    [Fact]
    public void A_failed_load_shows_its_error_like_Load_does()
    {
        var node = new PhoneticLoadAsync();
        var missing = new[] { new VLPath(Path.Combine(RealData.Processed, "phonetic", "xx.txt")) };
        var clock = Stopwatch.StartNew();
        var error = Record.Exception(() =>
        {
            while (clock.Elapsed < Patience)
            {
                node.Update(missing, null, out _, out _, out _);
                Thread.Sleep(5);
            }
        });
        Assert.IsType<FileNotFoundException>(error);
    }

    [Fact]
    public void TextLerp_Async_shows_the_source_standing_still_until_its_plan_is_ready()
    {
        var navigator = new Navigator(RealData.Orthographic("en"));
        var node = new TextLerpAsync();

        node.Update("cold dark night", "warm bright day", navigator, null, null, null, out var output, out var inProgress, out _);
        Assert.True(inProgress);
        Assert.NotNull(output);
        Assert.Equal("cold dark night", output!.Sample(0f).Text);
        Assert.Equal("cold dark night", output.Sample(1f).Text); // standing still

        var planned = UntilCompleted((out TextLerp? o, out bool p, out bool c) =>
            node.Update("cold dark night", "warm bright day", navigator, null, null, null, out o, out p, out c));
        Assert.Equal("warm bright day", planned.Sample(1f).Text);

        var direct = new TextLerp("cold dark night", "warm bright day", navigator);
        foreach (var progress in new[] { 0.25f, 0.5f, 0.75f })
            Assert.Equal(direct.Sample(progress).Text, planned.Sample(progress).Text);
    }

    [Fact]
    public void TextLerp_Async_drops_a_plan_whose_inputs_changed_before_it_was_ready()
    {
        var navigator = new Navigator(RealData.Orthographic("en"));
        var node = new TextLerpAsync();
        node.Update("cat", "dog", navigator, null, null, null, out _, out _, out _);
        node.Update("cat", "cow", navigator, null, null, null, out _, out _, out _);

        var planned = UntilCompleted((out TextLerp? o, out bool p, out bool c) =>
            node.Update("cat", "cow", navigator, null, null, null, out o, out p, out c));
        Assert.Equal("cow", planned.Sample(1f).Text);
        Assert.Equal("cow", planned.Target);
    }

    private delegate void Frame<T>(out T? output, out bool inProgress, out bool completed) where T : class;

    // Runs frames until a result is handed over; returns it.
    private static T UntilCompleted<T>(Frame<T> frame) where T : class
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < Patience)
        {
            frame(out var output, out _, out var completed);
            if (completed) return output!;
            Thread.Sleep(5);
        }
        throw new TimeoutException($"nothing was handed over within {Patience.TotalSeconds} s");
    }
}
