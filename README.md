# VL.TextInterpolation

A text-interpolation library for **vvvv gamma** — lerp between texts the way you lerp colors through color spaces.

## The idea

Interpolating two colors gives different in-betweens in RGB than in LAB, because each color space lays the same colors out differently. This library takes that literally for text: **elements** (characters or words) are laid out in **spaces** — by spelling, by sound, by meaning, by appearance — and a **navigator** moves between two elements *through* a space, passing through **real intermediate elements** along the way.

```
cat → dog   through spelling:   cat → cot → cog → dog
cat → dog   through meaning:    cat → household_pet → pet_animal → dog
cat → dog   blended 50/30/20:   cat → catfood → pet_food → dogfood → dog
```

The path is planned once; a progress scalar from 0 to 1 performs it in real time.

## The model

Five nouns (full design in [docs/DESIGN.md](docs/DESIGN.md)):

| Concept       | What it is |
| ------------- | ---------- |
| **Element**   | The thing being laid out: a character or a word. |
| **Space**     | How elements are laid out in relation to each other — gives distance + neighbours (`ISpace`). |
| **Navigator** | Moves between elements through one or more weighted spaces: plans the route (dials + affinities), performs it (behaviors). |
| **Affinity**  | Biases *which* elements are chosen (e.g. brevity). Stackable. |
| **Behavior**  | Shapes *how* the path plays over progress (stagger, wave, typewriter, shuffle). Stackable. |

**Spaces built in:** `AlphabetSpace`, `AsciiSpace` (characters) · `OrthographicSpace` (spelling), `GlyphSpace` (appearance), `PhoneticSpace` (sound), `SemanticSpace` (meaning — multilingual, charted). Spaces can be **deep-mixed**: a weighted blend votes together on each step.

**Travel modes:** `Walk` steps through neighbours (beam search; works in every space); `Gradient` follows the straight line through a charted space's coordinates (e.g. the meaning-line between two words) and picks the real words along it.

## Quick start (C#)

```csharp
using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;

// Characters through the alphabet
var lerp = new TextLerp("cat", "dog", new Navigator(new AlphabetSpace()));
Console.WriteLine(lerp.Sample(0.5f).Text);

// Words through spelling (an orthographic ladder over a vocabulary)
string[] vocab = { "cat", "cot", "cog", "dog", "the", /* … */ };
var ladder = new TextLerp("the cat", "the dog",
    new Navigator(new OrthographicSpace(vocab)));

// Deep mix: spelling and sound vote together on each step
var mix = new Navigator(
    new ISpace[] { new OrthographicSpace(vocab), new PhoneticSpace() },
    new[] { 0.6f, 0.4f });

// Meaning, across languages (needs a semantic pack — see docs/DATA.md)
var semantic = SemanticSpace.Load(@"src/Data/numberbatch/en-common.sempack");
var journey = new TextLerp("king", "queen",
    new Navigator(semantic, new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f)));

// Behaviors shape how the path performs
var typed = new TextLerp("hello", "world",
    new Navigator(new AlphabetSpace()),
    behaviors: new IBehavior[] { new Stagger(0.5f), new Wave() });
```

`new TextLerp(...)` plans (the expensive part — do it when inputs change); `Sample(progress)` reads the plan (cheap — call it every frame). `Sample` returns a `TextResult`: the `Text`, plus per-character `CharacterCell`s (origin, local progress, source/target indexes) and, with a multilingual semantic space in the mix, per-word `LanguageResult` — ready-made per-glyph instance data for a renderer.

## In vvvv gamma

Reference the project (or NuGet package once published) and patch:

`Create NavigatorOptions` → `Navigator` (spaces + weights as parallel spreads) → `TextLerp` → `Sample` driven by any progress animation. Whole-timeline shaping (ease, bounce, ping-pong) is deliberately **not** in the library — drive the progress pin with vvvv's own animation nodes.

## Data

The linguistic spaces are data-backed and the data is **not** in this repo (large, separately licensed):

- **PhoneticSpace** — IPA dictionaries ([open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict)).
- **SemanticSpace** — [ConceptNet Numberbatch](https://github.com/commonsense/conceptnet-numberbatch) embeddings (CC BY-SA 4.0), preprocessed into `.sempack` files with the `tools/PackBuilder` CLI.

See [docs/DATA.md](docs/DATA.md) for the full workflow. A space without its data is simply inert.

## Status

Working, tested (190+ tests), pre-release (`0.1.0-alpha`, not yet on NuGet). The design document [docs/DESIGN.md](docs/DESIGN.md) is the source of truth for the model and what's still open.

## License

Code: MIT (see [LICENSE](LICENSE)). External datasets keep their own licenses (notably ConceptNet Numberbatch, CC BY-SA 4.0 — attribution and share-alike apply to redistributed data derivatives such as `.sempack` files); see [docs/DATA.md](docs/DATA.md).
