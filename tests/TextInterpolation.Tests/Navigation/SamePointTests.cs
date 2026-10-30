using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Every language's words are points in one space. A word and its translations are ONE point —
/// the dictionary's translation tables say which (perro, chien and dog) — and so is the same word
/// in another form or language (triste and tristeza, silence and silent, plant and planta). A
/// journey never passes the same point twice — no two of its words closer than the space's
/// MinStep, whatever their languages (no pacifist … pacifista, no caballo right before horse).
/// Real meaning data.
/// </summary>
public class SamePointTests
{
    [Fact]
    public void A_word_and_its_translations_are_one_point()
    {
        var meaning = RealData.LoadSemantic("en", "es", "fr");
        foreach (var (a, b) in new[] { ("perro", "dog"), ("chien", "dog"), ("perro", "chien"), ("caballo", "horse"), ("reina", "queen") })
            Assert.True(meaning.Distance(a, b) == 0f, $"{a} / {b}: {meaning.Distance(a, b):F3}");
        // Words that are not translations of one another keep their distance.
        Assert.True(meaning.Distance("perro", "gato") > 0.12f);
        Assert.True(meaning.Distance("dog", "chat") > 0.12f);
    }

    [Fact]
    public void The_same_word_in_another_form_or_language_is_one_point()
    {
        var meaning = RealData.LoadSemantic("en", "es");
        foreach (var (a, b) in new[] { ("triste", "tristeza"), ("silence", "silent"), ("plant", "planta"), ("pacifist", "pacifista") })
            Assert.True(meaning.Distance(a, b) == 0f, $"{a} / {b}: {meaning.Distance(a, b):F3}");
        // Sharing a beginning is not enough: pain and paint mean different things.
        Assert.True(meaning.Distance("pain", "paint") > 0.12f);
    }

    [Fact]
    public void The_start_and_goal_in_other_languages_leave_room_for_the_way()
    {
        // With every language loaded, the words nearest a morning → evening line are morning and
        // evening again (matin, mattina, Abend, soir…). They are no waypoints, so they must not
        // crowd out the words that are: the journey still passes the day.
        var navigator = new Navigator(new[] { new SpaceOptions(RealData.LoadSemantic(RealData.Languages), Mode: TravelMode.Gradient) });
        foreach (var (from, to) in new[] { ("morning", "evening"), ("день", "ночь"), ("grape", "wine") })
        {
            var path = navigator.Travel(Route.Between(from, to));
            Assert.True(path.Count >= 5, $"{from} → {to}: {string.Join(" → ", path)}");
        }
    }

    [Theory]
    [InlineData(TravelMode.Gradient)]
    [InlineData(TravelMode.Walk)]
    public void A_journey_across_languages_never_passes_the_same_point_twice(TravelMode mode)
    {
        var meaning = RealData.LoadSemantic(RealData.Languages);
        var navigator = new Navigator(new[] { new SpaceOptions(meaning, Mode: mode) });
        foreach (var (from, to) in new[] { ("war", "peace"), ("mouse", "horse"), ("cat", "dog"), ("red", "blue"), ("night", "día"), ("perro", "cat"), ("vide", "cheio") })
        {
            var path = navigator.Travel(Route.Between(from, to));
            for (int i = 0; i < path.Count; i++)
                for (int j = i + 1; j < path.Count; j++)
                    if (!(i == 0 && j == path.Count - 1)) // the endpoints are given, not chosen
                        Assert.True(meaning.Distance(path[i], path[j]) >= 0.12f,
                            $"{path[i]} and {path[j]} are one point ({meaning.Distance(path[i], path[j]):F3}): {string.Join(" → ", path)}");
        }
    }
}
