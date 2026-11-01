# VL.TextInterpolation

A text-interpolation library for **vvvv gamma** — lerp between texts the way you lerp colors through color spaces.

## The idea

Interpolating two colors gives different in-betweens in RGB than in LAB, because each color space lays the same colors out differently. This library takes that literally for text: **elements** (characters or words) are laid out in **spaces** — by spelling, by sound, by meaning, by look — and a **navigator** moves between two elements *through* a space, passing through **real intermediate elements** along the way.

```
cat → dog   through spelling:   cat → cot → cog → dog
cat → dog   through meaning:    cat → household_pet → pet_animal → dog
cat → dog   mixed 50/30/20:     cat → catfood → pet_food → dogfood → dog
```

The path is planned once; a progress scalar from 0 to 1 performs it in real time.

## The model

Five nouns (full design in [docs/DESIGN.md](docs/DESIGN.md)):

| Concept       | What it is |
| ------------- | ---------- |
| **Element**   | The thing being laid out: a character or a word. |
| **Space**     | How elements are laid out in relation to each other — gives distance + neighbors (`ISpace`). |
| **Navigator** | Moves between elements through one or more weighted spaces, each with its own settings and affinities: plans the route, performs it (behaviors). |
| **Affinity**  | Biases *which* elements are chosen (length, rarity, language). Stackable. |
| **Behavior**  | Shapes *how* the path plays over progress (stagger, wave, typewriter, shuffle). Stackable. |

An image that helps: the navigator is a creature walking from A to B, and each space you give it is like a *sense* — of sound, of spelling, of look, of meaning; its weight is how much the creature trusts that sense.

**Spaces built in:** `Ordinal` (characters along an order: a language's alphabet, ASCII, Unicode, or any sequence) · `Orthographic` (spelling), `Visual` (look), `Phonetic` (sound), `Semantic` (meaning) — the last two multilingual; they and `Ordinal` (each character's position along its order) have coordinates. Spaces can be **deep-mixed**: a weighted mix votes together on each step.

**Travel modes:** `Walk` steps through neighbors (beam search; works in every space); `Gradient` follows the straight line through a space's coordinates (e.g. the meaning-line between two words) and picks the real words along it.

## Quick start (C#)

```csharp
using VL.TextInterpolation;
using VL.TextInterpolation.Behaviors;
using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Path = VL.Lib.IO.Path;

string data = @"…\src\Data\processed";   // data lives outside the repo; paths are always explicit

// Characters through the alphabet
var letters = new TextLerp("cat", "dog", new Navigator(Ordinal.Alphabet("en")));

// Meaning: one pack per language, loaded together — order never matters
var meaning = Semantic.Load(new[] {
    new Path(data + @"\semantic\en.sempack"),
    new Path(data + @"\semantic\es.sempack") });
// Each space travels its own way: meaning follows the straight line through it (the gradient),
// with its own pace and number of waypoints — nothing to tune; sound, spelling and look walk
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

// Deep mix: the spaces vote together on every step, each with its weight (and its own settings)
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

// Behaviors shape how the path performs over progress
var typed = new TextLerp("hello", "world",
    new Navigator(Ordinal.Alphabet("en")),
    behaviors: new IBehavior[] { new Stagger(0.5f), new Wave() });

// Plan once (above), then sample every frame
Console.WriteLine(royal.Sample(0.5f).Text);
```

What those journeys pass through on the real data:

```
royal     king → tito → reinado → realeza → monarch → reina → queen
crossing  night → nightly → medianoche → atardecer → saturday → noon → domingo → semana → day → día
animals   mouse → rat → hamster → gerbil → conejo → animal → burro → donkey → palomino → pony → caballo → horse
slow      day → daya → daga → naga → night
blended   cat → ratón → hamster → ferret → vet → pet → poodle → cachorro → dog
```

`new TextLerp(...)` plans (the expensive part — do it when inputs change); `Sample(progress)` reads the plan (cheap — call it every frame). `Sample` returns a `TextResult`: the `Text` and its `Elements` — each word (or character) on screen with what it journeys from and to, whether it shows the source, the target or a tween on the way, its own progress, its positions in both texts, its languages when a language-aware space is in the mix, and where it sits in the text — ready-made per-element instance data for a renderer.

## In vvvv gamma

Reference `src/VL.TextInterpolation/VL.TextInterpolation.csproj` (or the NuGet package once published) and patch:

`Load` in TextInterpolation › Spaces › Semantic (a spread of semantic-pack Paths) / `Load` in TextInterpolation › Spaces › Phonetic (a spread of phonetic-pack Paths) / `Alphabet` in TextInterpolation › Spaces › Ordinal → one `SpaceOptions` per space (its weight, and what it prefers; leave Mode, Min Gap and Max Steps empty for the space's own — or give Mode a `Walk` (Paths Explored, Drift, Surprise, Variation, Seed) or a `Gradient` (Drift)) → `Cons` them into one spread → `Navigator` (with `Avoid` for words a journey never passes — `Load` in TextInterpolation › Navigation › Profanity, with a spread of profanity-pack Paths) → `TextLerp` → `Sample` driven by any progress animation. Keep everything but `Sample` in a Cache region: planning runs when inputs change, sampling every frame. Loading and planning take from a fraction of a second to a few seconds; so the patch never waits, use their background versions — `Load (Async)` (beside each space's `Load`) and `TextLerp (Async)` — which redo their work when an input changes, keep the last result until the new one is ready (TextLerp (Async) shows the source text standing still until its first plan is), and tell you with `In Progress` and `On Completed`. Whole-timeline shaping (ease, bounce, ping-pong) is deliberately **not** in the library — drive the progress pin with vvvv's own animation nodes. Built for vvvv gamma 8 (.NET 10, VL.Core 2026.8.0-0282 — a preview, published on vvvv's own package feed, which the repository's `nuget.config` adds).

## Data

The linguistic spaces are data-backed and the data is **not** in this repo (large, separately licensed). Seven languages are supported with identical features — en, es, de, fr, it, ru, pt:

- **Semantic** — [ConceptNet Numberbatch](https://github.com/commonsense/conceptnet-numberbatch) embeddings (CC BY-SA 4.0), built into one semantic pack (`.sempack`) per language by the `tools/PackBuilder` CLI.
- **Phonetic** — IPA pronunciations from [open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) and, for Italian, Russian and Portuguese, [WikiPron](https://github.com/CUNY-CL/wikipron), built into one phonetic pack per language by the same CLI with the same vocabulary curation.
- **Rarity** (the affinity) — word rankings from [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords), built into one rarity pack per language.

`src/Data/sources/` holds the downloads as published (each folder has a `SOURCES.txt` with links and licenses); `src/Data/processed/` holds what the tools build from them. See [docs/DATA.md](docs/DATA.md) for the full workflow.

## Status

Pre-release (`0.1.0-alpha`, not yet on NuGet). The test suite runs against the real data and **fails** if it is missing — a green run means the real semantic, phonetic, rarity and profanity packs were exercised. Journeys in the tests step only through real vocabularies; made-up coordinates appear only where a test needs exact geometry (two words at the same spot, an evenly spaced line). The tests check rules; how good the journeys are is measured on 844 word pairs in seven languages with the tools in [tools/Evaluation](tools/Evaluation/README.md) — a fingerprint of every journey, measures, and blind ratings. The design document [docs/DESIGN.md](docs/DESIGN.md) is the source of truth for the model and what's still open.

## License

Code: MIT (see [LICENSE](LICENSE)). External datasets keep their own licenses (notably ConceptNet Numberbatch, CC BY-SA 4.0 — attribution and share-alike apply to redistributed data derivatives such as `.sempack` files); see [docs/DATA.md](docs/DATA.md).
