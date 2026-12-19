# VL.TextInterpolation

A text-interpolation library for **vvvv gamma**: lerp between texts the way you lerp colors through color spaces.

## The idea

Interpolating two colors gives different in-betweens in RGB than in LAB, because each color space lays the same colors out differently. This library takes that literally for text: **elements** (characters or words) are laid out in **spaces** (by spelling, by sound, by meaning, by look, by their place in an order), and a **navigator** moves between two elements *through* a space, passing through **real intermediate elements** along the way.

```
cat → dog   through spelling:   cat → cot → dot → dog
cat → dog   through meaning:    cat → siamese → rodent → gerbil → critter → animal → dalmatian → kennel → beagle → dachshund → dog
cat → dog   mixed 50/30/20:     cat → siamese → whiskers → hamster → critter → animal → mangy → dalmatian → kennel → beagle → dog
```

(English packs; give meaning fewer Max Steps for a shorter line.)

The journeys are planned once; a progress value from 0 to 1 plays them in real time.

## The model

Six nouns (full design in [docs/DESIGN.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DESIGN.md)):

| Concept       | What it is |
| ------------- | ---------- |
| **Element**   | The thing being laid out: a character or a word. |
| **Space**     | How elements are laid out in relation to each other; gives distance + neighbors (`ISpace`). |
| **Navigator** | Finds the way between two elements through one or more weighted spaces, each with its own settings and affinities: plans the route. |
| **Lerp**      | `TextLerp`: pairs the elements of two texts, has the navigator plan each pair's journey, and plays them all together over progress. |
| **Affinity**  | Biases *which* elements the navigator chooses (length, rarity, language). Stackable. |
| **Behavior**  | Shapes *how* the lerp plays each journey over progress (stagger, wave, typewriter, shuffle). Stackable. |

An image that helps: the navigator is a creature walking from A to B, and each space you give it is like a *sense*: of sound, of spelling, of look, of meaning, of order; its weight is how much the creature trusts that sense. A text sends one such creature out for every pair of its elements; the lerp sets them all off along one progress, and its behaviors decide when each one moves.

**Spaces built in:** `Ordinal` (characters along an order: a language's alphabet, ASCII, Unicode, or any sequence; any of them can wrap, a wheel that only turns forward like a split-flap drum) · `Orthographic` (spelling), `Visual` (look), `Phonetic` (sound), `Semantic` (meaning). The last two are multilingual; they and `Ordinal` (each character's position along its order) have coordinates. Spaces can be **deep-mixed**: a weighted mix votes together on each step.

**Travel modes** (each space has its own, set by its Mode): `Walk` steps through neighbors (beam search; works in every space); `Gradient` follows the straight line through a space's coordinates (the meaning-line between two words, the order between two characters) and picks the real elements along it. A mix travels the way of the space that counts most.

## Quick start (C#)

```csharp
using VL.TextInterpolation;
using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Path = VL.Lib.IO.Path;

string data = @"…\packs";   // the packs are not in the repo or the package: build your own (see Data); paths are always explicit

// Characters through the alphabet
var letters = new TextLerp("cat", "dog", new Navigator(Ordinal.Alphabet("en")));

// Meaning: one pack per language, loaded together; order never matters
var meaning = Semantic.Load(new[] {
    new Path(data + @"\semantic\en.sempack"),
    new Path(data + @"\semantic\es.sempack") });
// Each space travels its own way: meaning follows the straight line through it (the gradient),
// with its own pace (how many steps it takes), nothing to tune; sound, spelling and look walk
var royal = new TextLerp("king", "queen", new Navigator(meaning));
var crossing = new TextLerp("night", "día", new Navigator(meaning));

// Prefer everyday words: the rarity packs rank each language's words, most common first, so a
// journey favors the words people actually use over rare ones
var everyday = Rarity.Load(new[] {
    new Path(data + @"\rarity\en.txt"),
    new Path(data + @"\rarity\es.txt") });
var plain = new Navigator(new[] {
    new SpaceOptions(meaning, Affinities: new[] { new WeightedAffinity(everyday, 0.3f) }) });
var animals = new TextLerp("mouse", "horse", plain);

// Sound: one phonetic pack per language, the same symmetric loading; spelling over the vocabulary
var sound = Phonetic.Load(new[] {
    new Path(data + @"\phonetic\en.txt"),
    new Path(data + @"\phonetic\es.txt") });
var spelling = new Orthographic(meaning.Elements);

// Each space has its own settings; set one and the rest stay the space's own. MaxSteps is the
// pace: the most steps a journey takes (fewer make them bigger)
var brisk = new TextLerp("day", "night", new Navigator(new[] { new SpaceOptions(spelling, MaxSteps: 3) }));

// Deep mix: the spaces vote together on every step, each with its weight; the journey travels the
// way of the space that counts most (here meaning's line), and every space keeps its own Min Gap
// and affinities
var mix = new Navigator(new[] {
    new SpaceOptions(meaning, Weight: 0.5f),
    new SpaceOptions(spelling, Weight: 0.3f),
    new SpaceOptions(sound, Weight: 0.2f) });
var blended = new TextLerp("cat", "dog", mix);

// Keep profane words off the way: the profanity packs list each language's vulgar words and
// slurs, and a journey never passes one (it may still start or end on one)
var profanity = Profanity.Load(new[] {
    new Path(data + @"\profanity\en.txt"),
    new Path(data + @"\profanity\es.txt") });
var clean = new TextLerp("dream", "reality", new Navigator(sound, avoid: profanity));

// Behaviors, given to the lerp, shape how each journey plays over progress
var typed = new TextLerp("hello", "world",
    new Navigator(Ordinal.Alphabet("en")),
    behaviors: new IBehavior[] { new Stagger(0.5f), new Wave() });

// Plan once (above), then sample every frame
Console.WriteLine(royal.Sample(0.5f).Text);
```

What those journeys pass through on the real data (English and Spanish packs, 2026-11-29):

```
royal     king → tito → kingship → reinado → príncipe → royal → empress → queen
crossing  night → nocturno → tonight → midnight → atardecer → noon → domingo → week → día
animals   mouse → rat → rodent → hamster → cat → rabbit → animal → res → cow → caballero → steed → horse
brisk     day → dag → dig → night
blended   cat → miau → michi → tigger → ferret → vet → kennel → beagle → dog
clean     dream → trim → trip → trippy → charity → rarity → reality
```

`new TextLerp(...)` plans (the expensive part: do it when inputs change); `Sample(progress)` reads the plan (cheap: call it every frame). `Sample` returns a `TextResult`: the `Text`, the overall `Progress`, and its `Elements`. Each element is a word or character on screen (or a whole line or block appearing or disappearing), with what it journeys from and to, whether it shows the source, the target or a tween on the way, its own progress, its positions in both texts, its languages when a language-aware space is in the mix, and where it sits in the text: ready-made per-element instance data for a renderer.

## In vvvv gamma

For vvvv gamma 8 and newer.

**Install.** Press Ctrl+F3 for vvvv's package manager, Packman, choose *Browse Packs*, find VL.TextInterpolation and click *Add*. The package is also attached to each [release](https://github.com/ravazquez/VL.TextInterpolation/releases): put the `.nupkg` in a folder and name that folder as a package source in a `nuget.config` beside your patch, as the Gray Book's [Project Setup](https://thegraybook.vvvv.org/reference/best-practice/project-setup.html) shows.

**Start.** Press F1 with nothing selected for the Help Browser, and look for TextInterpolation. Start with *HowTo Download and build language packs*: the spaces of meaning and sound need packs, which the package does not include (see [Data](#data)). These work without any: *Example Departure board*, *Example Text picture morph*, *HowTo Lerp text through an order of characters* and *HowTo Lerp text by spelling with your own word list*. With a node selected, F1 opens the help patch that shows it.

**Patch.** From the spaces to the text on screen:

1. Load your spaces, under TextInterpolation › Spaces: `Load` in Semantic and in Phonetic (each takes packs or a folder of them), `Alphabet` in Ordinal, and others.
2. Give each space a `SpaceOptions`: its weight and what it prefers. Leave Mode, Min Gap and Max Steps empty for the space's own, or give Mode a `Walk` (Paths Explored, Drift, Surprise, Variation, Seed) or a `Gradient` (Drift). `Cons` them into one spread.
3. Connect the spread to a `Navigator`. Its `Avoid` takes the words a journey never passes: `Load` in TextInterpolation › Navigation › Profanity.
4. Connect the navigator to a `TextLerp`, with the two texts.
5. Connect the lerp to `Sample`, and any animation from 0 to 1 to its Progress.

Keep everything but `Sample` in a Cache region: planning runs when inputs change, sampling every frame.

**Never wait.** Loading and planning take from a fraction of a second to a few seconds. `Load (Async)`, beside each space's `Load`, and `TextLerp (Async)` do it in the background: they redo their work when an input changes, keep the last result until the new one is ready (`TextLerp (Async)` shows the source text standing still until its first plan is), and tell you with `In Progress` and `On Completed`.

Shaping the whole timeline (ease, bounce, ping-pong) is deliberately **not** in the library: drive Progress with vvvv's own animation nodes.

**Working on the library.** The repository is laid out as the package. Build it (`dotnet build tools/PackBuilder`) with vvvv closed, because a running vvvv holds the library, and the patches in `help/` open as they are. To use it as a package in your own patches, start vvvv with `--package-repositories` naming the folder that holds the repository.

## Data

The linguistic spaces are data-backed and the data is **not** in this repo (large, separately licensed). Seven languages are supported with identical features (en, es, de, fr, it, ru, pt):

- **Semantic**: [ConceptNet Numberbatch](https://github.com/commonsense/conceptnet-numberbatch) embeddings (CC BY-SA 4.0), built into one semantic pack (`.sempack`) per language by PackBuilder.
- **Phonetic**: IPA pronunciations from [open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) and, for Italian, Russian and Portuguese, [WikiPron](https://github.com/CUNY-CL/wikipron), built into one phonetic pack per language with the same vocabulary curation.
- **Rarity** (the affinity): word rankings from [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords), built into one rarity pack per language.
- **Profanity** (for `Avoid`): each language's vulgar words and slurs, from [Wiktionary](https://kaikki.org)'s sense tags and our own lists of the words the tags miss, built into one profanity pack per language.

Every pack's vocabulary is checked against Wiktionary, so only an ordinary dictionary entry makes a word. Each user downloads the sources and builds their own packs; nothing is distributed. The **`PackBuilder` node** (TextInterpolation › Packs) does it, once, for the languages you choose: give it their codes, press `Licenses` to read what they ask of you, `Download` (about 7 GB for one language plus English), then `Build` (a few minutes). Each pack gets a credits file beside it naming the datasets it was built from and their licenses. Then the **`PackFolders` node**, beside it, gives each `Load` its folder, such as `...\packs\semantic` under `Folder` (by default `%LOCALAPPDATA%\VL.TextInterpolation`), so a patch works on any machine where the packs are built. Until a kind of pack is built its output is empty and a `Load (Async)` simply waits, then loads by itself once the packs are there. [docs/DATA.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DATA.md#getting-the-packs) lists every source, link and license, and how to build by hand. Without packs, `Ordinal` works as it is, and `Orthographic` and `Visual` work over a word list of your own.

## Status

Pre-release (`0.1.0-alpha`), for vvvv gamma 8 and newer. The test suite runs against the real data and **fails** if it is missing, so a green run means the real semantic, phonetic, rarity and profanity packs were exercised. Journeys in the tests step only through real vocabularies; made-up coordinates appear only where a test needs exact geometry (two words at the same spot, an evenly spaced line). The tests check rules; how good the journeys are is measured on 844 word pairs in seven languages with the tools in [tools/Evaluation](https://github.com/ravazquez/VL.TextInterpolation/blob/main/tools/Evaluation/README.md): a fingerprint of every journey, measures, and blind ratings. The design document [docs/DESIGN.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DESIGN.md) is the source of truth for the model and what's still open.

## License

Code: MIT (see [LICENSE](https://github.com/ravazquez/VL.TextInterpolation/blob/main/LICENSE)). The packs are built from datasets with their own licenses (ConceptNet Numberbatch, Wiktionary and the frequency lists are CC BY-SA 4.0, so attribution and share-alike apply to every pack) and keep them; [docs/DATA.md](https://github.com/ravazquez/VL.TextInterpolation/blob/main/docs/DATA.md#licenses) lists each one and what it asks of a pack.
