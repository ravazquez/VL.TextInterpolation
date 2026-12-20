# VL.TextInterpolation

**Lerp text the way you lerp colors.** A library for [vvvv gamma](https://visualprogramming.net) that takes one text to another through real words, in real time.

![One color and one word traveling at the same time: orange to blue through RGB, Lab and hue, and fire to water through spelling, sound and meaning](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/hero.gif)

Halfway from orange to blue you find one color in RGB, another in Lab and another along the hue, because each color space lays out the same colors in its own way. Words can be laid out too. By spelling, *late* lies between *fire* and *water*. By sound, *lawyer* does. By meaning, *hydrant*.

So pick a space, or mix several, and give the library two texts. It plans a journey for every word or character between them, and a progress from 0 to 1 plays them all. Nothing on the way is made up: every step is a real word of your languages, or a real character of your alphabet.

**In this page:** [What you can make](#what-you-can-make) · [Get started](#get-started) · [How it works](#how-it-works) · [Patch it](#patch-it) · [Use it from C#](#use-it-from-c) · [Work on the library](#work-on-the-library) · [Language packs](#language-packs)

## What you can make

| ![A split-flap departure board turning from Berlin, Paris, Oslo and Lisbon to Tokyo, Lima, Cairo and Sydney](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/board.gif) | ![The Earth drawn in characters turning into Saturn](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/picture.gif) |
| :--- | :--- |
| **A departure board.** Every character turns through a drum of letters, flap by flap, in 3D. *Example Departure board* | **Pictures made of text.** The characters travel along an order of brightness, so the Earth becomes Saturn. *Example Text picture morph* |
| ![Blake's Tyger turning into Dickinson's Hope, word by word](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/poem.gif) | ![The cold night becoming a warm morning, each word with its own progress](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/elements.gif) |
| **A poem that rewrites itself.** Blake's tiger becomes Dickinson's hope, word by word, by meaning. *Example A poem that rewrites itself* | **Every word on its own.** Each one tells you where it is in the text, what it comes from, what it becomes and how far it has come. *HowTo Draw each element on its own* |
| ![Three journeys from one language to another: night to día, winter to été, tierra to étoile](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/languages.gif) | ![Spring rain becoming autumn wind in five different timings](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/behaviors.gif) |
| **From one language to another.** Meaning has no borders, so a journey can set off in English and arrive in Spanish. *HowTo Lerp text across languages* | **Your own timing.** Behaviors decide when each word or character sets off, and they stack. *HowTo Shape how the elements play* |

The names in italics are help patches that come with the package. The departure board was filmed in vvvv; the other pictures are drawn from the library's own results, frame by frame.

## Get started

You need vvvv gamma 8 or newer.

1. **Install it.** Press Ctrl+F3 for Packman, vvvv's package manager, choose *Browse Packs*, find VL.TextInterpolation and click *Add*.
2. **Play with it.** Press F1 with nothing selected and look for TextInterpolation in the Help Browser. These patches work right away:
   - *Example Departure board*
   - *Example Text picture morph*
   - *HowTo Lerp text through an order of characters*
   - *HowTo Lerp text by spelling with your own word list*
3. **Give it words.** Meaning and sound need language packs, which your machine builds once from open datasets. *HowTo Download and build language packs* does it with three buttons (see [Language packs](#language-packs)).

With one of the library's nodes selected, F1 opens the help patch that shows it.

The package is also attached to each [release](https://github.com/ravazquez/VL.TextInterpolation/releases). To install it from there, put the `.nupkg` in a folder and name that folder as a package source, as in [Make your own package](#make-your-own-package).

## How it works

Think of the navigator as a creature walking from one word to another. Every space you give it is a *sense*: of spelling, of sound, of look, of meaning, of order. The weight of a space is how much the creature trusts that sense. A text sends out one creature for every pair of its words, or of its characters.

| Part | What it is |
| --- | --- |
| **Element** | What travels: a word or a character. |
| **Space** | How elements are laid out: which ones are close together, and how far apart two of them are. |
| **Navigator** | Finds the way between two elements, through one space or several. |
| **Lerp** | Pairs up the elements of two texts, has the navigator plan each pair's journey, and plays them all along one progress. |
| **Affinity** | What the navigator prefers on the way: everyday words, short words, some languages over others. |
| **Behavior** | When each element moves: one after another, in a wave, like a typewriter, in a random order. |

### The spaces

The same two words take a different way through each space:

| Space | Lays out | From *fire* to *water* |
| --- | --- | --- |
| `Orthographic` | words by spelling | fire → fare → fate → late → later → water |
| `Visual` | words by the look of their letters | fire → fine → time → timer → tamer → tater → water |
| `Phonetic` | words by sound | fire → liar → lawyer → water |
| `Semantic` | words by meaning | fire → flame → extinguisher → hydrant → sewer → waterworks → water |
| `Phonetic` and `Orthographic`, half and half | words by sound and spelling at once | fire → wire → water |
| `Ordinal` | characters by their place in an order: an alphabet, ASCII, a range of Unicode, or a string you type | f → g → h → … → w, for the first letter |

These are the English packs, with everyday words preferred (`Rarity`, weight 0.3), vulgar words avoided, and at most 6 steps by meaning. In a mix the spaces vote together on every step, so *wire* wins by being close to both words in both ways.

### The way there

- **Walk** goes from neighbor to neighbor. It works in every space, and it can wander: give it some Surprise or Variation and a Seed.
- **Gradient** follows the straight line between two elements, as a color gradient does, and picks the real elements lying along it. It needs a space with coordinates: meaning, sound or an order.

Each space has the mode that suits it best, and a mix travels the way of the space that counts most. A long step takes longer than a short one; that is why the stops in the picture at the top are not evenly spaced.

Easing, bouncing and looping are not in the library on purpose: shape the progress with vvvv's own animation nodes.

The whole design, with its reasons, is in [docs/DESIGN.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DESIGN.md).

## Patch it

This is a whole patch, running in vvvv:

![A small vvvv patch: two texts, an alphabet, a navigator and a stagger go into a TextLerp, and Sample plays it with an LFO](https://raw.githubusercontent.com/ravazquez/VL.TextInterpolation/main/docs/images/patch.gif)

1. **A space.** `Alphabet` here. For words, `Load` in Semantic or Phonetic takes your packs.
2. **A `Navigator`** that travels through it. For several spaces, give each one a `SpaceOptions` (its weight, how many steps it may take, what it prefers) and `Cons` them together. `Avoid` takes the words a journey must never pass.
3. **A `TextLerp`** with the two texts, the navigator and, if you like, some behaviors.
4. **`Sample`** with a progress from 0 to 1: an LFO, a slider, a sensor, a sound.
5. **The result:** its `Text`, or its `Elements` to draw each one on its own.

Planning happens when an input changes and sampling happens every frame, so keep everything but `Sample` in a Cache region.

**It never has to wait.** Big spaces take a moment to load. `Load (Async)` and `TextLerp (Async)` work in the background: they keep their last result until the new one is ready, and tell you with `In Progress` and `On Completed`.

## Use it from C#

```csharp
using VL.TextInterpolation;
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Path = VL.Lib.IO.Path;

// Characters through the alphabet. No packs needed.
var letters = new TextLerp("cat", "dog", new Navigator(Ordinal.Alphabet("en")));
Console.WriteLine(letters.Sample(0.5f).Text);
// chm

// Words need packs: the files of each kind, or a whole folder of them.
string packs = @"…\packs";
Path[] Pack(string file) => [new Path($@"{packs}\{file}")];

var meaning = Semantic.Load(Pack(@"semantic\en.sempack"));
var everyday = Rarity.Load(Pack(@"rarity\en.txt"));
var avoid = Profanity.Load(Pack(@"profanity\en.txt"));

// The navigator plans through one space or several, each with its own settings.
var navigator = new Navigator(
    [new SpaceOptions(meaning, MaxSteps: 6, Affinities: [new WeightedAffinity(everyday, 0.3f)])], avoid);
Console.WriteLine(string.Join(" → ", navigator.Travel(Route.Between("fire", "water"))));
// fire → flame → extinguisher → hydrant → sewer → waterworks → water

// The lerp plans once, when you create it. Sampling is cheap: do it every frame.
var lerp = new TextLerp("the cold night", "a warm morning", navigator, behaviors: [new Stagger(0.5f)]);
var now = lerp.Sample(0.5f);
Console.WriteLine(now.Text);
// a sweltering night

foreach (var e in now.Elements)
    Console.WriteLine($"{e.Text}: {e.From} → {e.To}, {e.Origin}, {e.Progress:0.00}");
// a: the → a, Target, 1.00
// sweltering: cold → warm, Tween, 0.50
// night: night → morning, Source, 0.00
```

## Work on the library

For when you want to change it, add to it, or try what isn't in a release yet. You don't need the NuGet package for any of it, unless you want to write your nodes in a project of your own or export an application.

### Build it

You need Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```
git clone https://github.com/ravazquez/VL.TextInterpolation vl-libs/VL.TextInterpolation
cd vl-libs/VL.TextInterpolation
dotnet build tools/PackBuilder
dotnet run --project demo/TextInterpolation.Demo
```

The build puts the library in `lib/net10.0` and the pack builder in `packbuilder`, which gives the folder the same layout as the package. The demo prints a few journeys in the console, the first ones without any packs.

Close vvvv before you build: while it runs, it holds on to the library's files.

### Use it in vvvv

Start vvvv with the folder that *contains* your clone:

```
vvvv.exe --package-repositories C:\path\to\vl-libs
```

VL.TextInterpolation is now a package like any other, and your clone wins over an installed one of the same name. Reference it in your own patches, or open the ones in the clone's `help` folder. The Gray Book tells more in [Contributing](https://thegraybook.vvvv.org/reference/extending/contributing.html).

### Change it while a patch runs

Add `src/VL.TextInterpolation.csproj` to a test patch as an existing file (Ctrl+Shift+E in vvvv 8.1), in place of the package. From then on, every time you save a `.cs` file, vvvv compiles it and swaps it in without stopping the patch. This is the quickest way to tune a behavior or an affinity by eye, and you don't have to close vvvv.

### Extend it

Every public class is a node by itself, and every part of the model is a small interface:

| To add | Implement | It answers |
| --- | --- | --- |
| a behavior | `IBehavior` | how far along is this element, at this progress? |
| an affinity | `IAffinity` | how unwelcome is this word, from 0 to 1? |
| a space | `ISpace` | how far apart are two elements, and which ones are near this one? |
| a space with coordinates | `ICoordinateSpace` | where does each element lie? (This is what a gradient follows.) |
| a pairing | `IPairing` | which element of the source becomes which one of the target? |

This is all it takes to write a behavior that starts with the last element, and an affinity for words without a certain letter:

```csharp
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Behaviors;

namespace MyNodes;

/// <summary>Like Stagger, but the last element sets off first.</summary>
public sealed record Reverse(float Amount = 0.5f) : IBehavior
{
    public float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0)
        => new Stagger(Amount).LocalProgress(count - 1 - index, count, progress, steps, longest);
}

/// <summary>Prefers words without a certain letter.</summary>
public sealed class Without(char letter = 'e') : IAffinity
{
    public string Name => $"Without {letter}";

    public float Penalty(string candidate, IReadOnlyList<string> languages)
        => candidate.Contains(letter) ? 1f : 0f;
}
```

With `Without('e')` at weight 1, a journey by meaning from *bread* to *wine* leaves its e's behind:

```
before   bread → dough → pizza → cheese → fruit → juice → drink → grape → wine
after    bread → sandwich → pizza → pasta → marinara → marsala → cognac → chablis → wine
```

Your classes can live in two places:

- **In your own project.** In vvvv, choose *New > C# File* in the quad menu: it makes a C# project beside your patch and references it. Add `<PackageReference Include="VL.TextInterpolation" Version="0.1.0-alpha" />` to that `.csproj`, and the two classes above are nodes under MyNodes. This one needs the package: a released one, or [your own](#make-your-own-package).
- **In the library.** Put the file in the folder of its kind, such as `src/Behaviors`, with that folder's namespace. Build, start vvvv, and the node is there beside the built-in ones.

### Test it

```
dotnet test tests/TextInterpolation.Tests
```

The tests run on the real words of all seven languages, so they need the packs. Without them most tests fail, and say which pack is missing. Build them with the `PackBuilder` node (choose all seven languages; about 9.5 GB to download) and the tests find them by themselves, or build them by hand into `src/Data/processed` as [docs/DATA.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DATA.md) explains.

The tests check the rules. How *good* the journeys are is measured with [tools/Evaluation](https://github.com/ravazquez/VL.TextInterpolation/blob/main/tools/Evaluation/README.md), on 844 pairs of words: run it before and after a change to see every journey that moved.

### Make your own package

Exporting an application from vvvv needs a real package, not a source folder. To make one from your clone, first give it a version of its own in `deployment/VL.TextInterpolation.nuspec`, such as `0.1.0-mine`, so that it is never mistaken for a released one. Then:

```
dotnet pack src/VL.TextInterpolation.csproj -c Release -o out
```

The package is now in `out`. Tell vvvv about that folder with a `nuget.config` beside your patch (more in the Gray Book's [Project Setup](https://thegraybook.vvvv.org/reference/best-practice/project-setup.html)):

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="my packages" value="C:\path\to\out" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

### Where things are

| Folder | What is in it |
| --- | --- |
| `src` | The library: one folder each for spaces, navigation, behaviors, affinities, pairings, goals, results and packs. |
| `help` | The help patches. |
| `tests` | The tests. |
| `demo` | Two console programs to try things in. |
| `tools/PackBuilder` | The program that turns datasets into packs. |
| `tools/Evaluation` | Measures how good the journeys are. |
| `deployment` | What the package says about itself: its version, description and files. |
| `docs` | [DESIGN.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DESIGN.md) is the model and its reasons. [DATA.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DATA.md) is every dataset, every step of a build, and how to add a language or data of your own. |

Found a journey that makes no sense, or a word that isn't one? [Open an issue](https://github.com/ravazquez/VL.TextInterpolation/issues) with the two words, the languages and your settings.

## Language packs

The library speaks English, Spanish, German, French, Italian, Russian and Portuguese, and does the same in all of them. Its words come from open datasets with their own licenses, so the package doesn't include them: your machine downloads them from their publishers and builds its own packs, once.

| Pack | For | Built from |
| --- | --- | --- |
| Semantic | `Semantic` | [ConceptNet Numberbatch](https://github.com/commonsense/conceptnet-numberbatch) |
| Phonetic | `Phonetic` | [ipa-dict](https://github.com/open-dict-data/ipa-dict), and [WikiPron](https://github.com/CUNY-CL/wikipron) for Italian, Russian and Portuguese |
| Rarity | `Rarity`, to prefer everyday words or rare ones | [FrequencyWords](https://github.com/hermitdave/FrequencyWords) |
| Profanity | `Avoid`, to keep vulgar words and slurs off the way | [Wiktionary](https://kaikki.org), and our own lists |

Every word is checked against Wiktionary, to keep names, abbreviations and typos out.

**Build them** with the `PackBuilder` node. Give it your languages, press `Licenses` to read what the datasets ask of you, then `Download` (about 7 GB for one language plus English, 9.5 GB for all seven), then `Build` (a few minutes). The packs themselves take about 150 MB.

**Use them** with the `PackFolders` node, which gives every `Load` its folder, so your patch works on any machine that has the packs. Until a pack is there, a `Load (Async)` simply waits for it.

**Without packs**, `Ordinal` works as it is, and `Orthographic` and `Visual` work with a word list of your own.

[docs/DATA.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DATA.md#getting-the-packs) has every source, link and license, and how to build by hand.

## Status

This is a first pre-release, `0.1.0-alpha`, for vvvv gamma 8 and newer. [CHANGELOG.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/CHANGELOG.md) says what is in it, and [docs/DESIGN.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DESIGN.md) says what is still open.

## License

The code is under the [MIT license](https://github.com/ravazquez/VL.TextInterpolation/blob/main/LICENSE).

The packs you build keep the licenses of their datasets. Numberbatch, Wiktionary and the frequency lists are CC BY-SA 4.0, so every pack asks for attribution and share-alike; each one comes with a credits file that names its sources. [docs/DATA.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DATA.md#licenses) lists them all.

The Earth picture is drawn from [Natural Earth](https://www.naturalearthdata.com) coastlines and Saturn from a photograph by NASA's Cassini spacecraft (2009), both in the public domain.
