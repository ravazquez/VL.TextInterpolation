# VL.TextInterpolation — Design Direction

**Status:** working draft, last crystallized 2026-07-04. A *living* document — the design direction, not a spec. Sections tagged **[decided]**, **[deferred]** (agreed, build later), **[open]** (still to work out).

---

## 0. One-paragraph summary

A text-interpolation library for vvvv gamma. The founding idea is **"lerp text the way you lerp colors through different color spaces."** Taken literally: you have **elements** (colors, characters, words), a **space** lays them out in relation to each other (in however many dimensions), and moving between two elements through different spaces yields different in-betweens — exactly as interpolating two colors looks different in RGB vs LAB. A **navigator** does the moving.

---

## 1. The core model **[decided]**

Four nouns, and that's almost the whole thing:

- **Element** — the thing being laid out: a character, or a word. (The element kind is the granularity.)
- **Space** — *how elements are laid out in relation to each other.* The layout. Gives **distance** between any two elements and their **neighbours**. The same elements have many spaces (the 26 letters have an alphabet layout *and* an ASCII layout; the same words have a sound layout *and* a spelling layout *and* a meaning layout) — just as RGB and LAB are two layouts of the same colors.
- **Navigator** — *moves between elements through a space.* It does two jobs:
  - **plans the route** — *where it goes* (which elements form the path): a **travel mode** (Walk = neighbour steps; Gradient = the straight line through a charted space's coordinates), built-in dials (stride, drift, beam, budget, min-step) + a stack of **affinities**.
  - **performs the route** — *how it moves* (how progress plays the path): a stack of **behaviors**.
- **Affinity** — biases *which* elements get chosen (brevity, prefer-language). Stackable. → planning.
- **Behavior** — shapes *how* the chosen path is performed over progress (stagger, wave, typewriter, shuffle). Stackable. → performance.

> **A space is the layout of elements. A navigator moves between them — planning the route with dials + affinities, performing it with behaviors.**

The crisp tests that keep the categories clean:
- *Space vs not* — "does it define how elements are laid out relative to each other?"
- *Affinity vs behavior* — "does it change **which** elements are on the path (affinity), or **how** the path is played (behavior)?"

## 2. Spaces **[decided]**

- A space is `ISpace`: **distance** between two elements (0 = same, 1 = far) + **propose** neighbours. Elements are strings (a character is a length-1 string), so one interface covers character and word spaces alike.
- Some spaces are **charted** (`ICoordinateSpace`): every element also has a *coordinate*, not just pairwise distances. Semantic charts words by their embedding vectors; **Phonetic charts them by weight-scaled phonetic-feature vectors** (a *total* chart — unknown words are charted by the same fallback transcription that scores them, so sound-gradients never hit an uncharted endpoint). Having a chart is what enables Gradient travel (§3). The phonetic chart is **sequence-aware** (interleaved phoneme-feature bigrams, boundary-weighted — after Parrish, AIIDE 2017): order is encoded, so sound-gradients ride rhyme ladders and alliterative drifts (whisper → whimper → scavenger → youngster → munster → thunder). **Mode guidance for sound:** the chart is a word's sound *texture*, so Gradient gives texture **drift**; the true sound **morph** is **Walk** — its alignment-based phonetic distance makes each step a near-single-sound edit (night → nice → knife → rife → wife → life → live → love; whisper → sister → cinder → thunder; dials that produce this: beam ~16, MinStep ~0.02, ProposalsPerStep ~32, over a curated vocabulary). Pick the mode by the aesthetic you want. A space may also be **language-aware** (`ILanguageAware`): it knows which language each element belongs to and feeds the `LanguageResult` (§10).
- **Character spaces** (1-D-ish layouts): Alphabet (letter order), Ascii (codepoint order), and room for Keyboard, glyph-shape, …
- **Word spaces**: Phonetic (sound), Orthographic (spelling), **Glyph (appearance — how words *look*)**, **Semantic (meaning — built, charted, language-aware)**. Orthographic & Glyph share `WeightedEditDistanceSpace` — a dictionary-backed weighted edit distance with a pluggable per-character substitution cost (binary for spelling, glyph-shape distance for appearance via `GlyphSimilarity`, a curated Unicode-confusables table v1 / font-render later).
- The **element kind is the space's granularity** — a space declares whether it lays out characters or words.
- *Same elements → many spaces.* Picking the space is picking the layout you travel.
- **Old "spaces" that were really layout + movement fused:** `SplitFlap` = a *drum space* (cyclic character layout) + a *forward-only* planning constraint. `Alphabetic`-cycling = the alphabet space + adjacency stepping. The new model pulls layout and movement apart, so each is reusable.

## 3. The navigator — planning **[decided; built]**

Two **travel modes**, selected on `NavigatorOptions.Mode`:

**Walk** — step through neighbours, judged by the mixed distance. A beam search (default width 8) keeps the most promising partial paths alive so it can route around local dead-ends instead of jumping. Works in every space — it needs only distances and proposals.

```
step cost  = Stride · step(current, candidate)²         // superlinear: many small steps beat one jump
path score = Σ step costs + remaining(head, goal)        // + Σ affinity penalties per step
```

**Gradient** — draw the straight line from A to B through a charted space's coordinates, project *every* element onto it (t = its true progress along the axis, off-line = how far it sits from the line), split the line into StepBudget segments, and keep a near-the-line candidate pool per segment (width set by Drift). The path is then the **advancing chain** through that corridor: a dynamic program picks at most one word per segment such that, **once the journey has left its start, every waypoint sits strictly closer to the goal (mixed distance) than the one before** — no in-and-out wobble, no stepping away and coming back, and a route never revisits its own earlier words. Leaving the start is free: the start anchors the line, it is not a waypoint (requiring the first waypoint to beat the start would collapse close pairs like king → queen into a single jump). Among advancing chains, the most waypoints win (a journey covers its span — it is deliberately not a shortest path), with mixed path length + affinities breaking ties. Uncharted endpoints fall back to Walk.

**The dials** (mode-aware where noted — one idea, read per mode):

- **Stride** *(Walk)* — weight on step cost. Higher → smaller, smoother steps.
- **Drift** — *permission to stray from the direct path.* Walk: how much a step may fail to progress toward the goal before rejection (0 = strict beeline, can dead-end; raise to escape valleys). Gradient: how far beyond the most on-line element a waypoint may sit (0 = strictest gradient; raise to let the blend pick near-the-line alternatives).
- **BeamWidth** *(Walk)* — candidate paths kept alive. 1 = greedy; 8 default; 32–64 for one important lerp.
- **StepBudget** — Walk: max steps per leg. Gradient: number of line segments = max waypoints (the gradient's resolution).
- **MinStep** — minimum distance a step must cover; skips near-synonyms so each waypoint is a distinct concept (~0.15 suits Semantic; 0 for character spaces).

| | **Low drift** | **High drift** |
|---|---|---|
| **Short stride** | smooth crawl *(default)* | scenic ramble, still arrives |
| **Long stride** | abrupt beeline | chaotic hopping |

**Graceful arrival:** in Walk the goal is reached only when it surfaces as a real neighbour (cheapest arrival wins); otherwise the closest attempt plus a final jump to the anchor.

## 4. Affinities — *where it goes* **[decided]**

- A preference that re-ranks candidates without proposing any (brevity, prefer-common, prefer-letter, prefer-language). **Built: `BrevityAffinity`; `FrequencyAffinity` — the register dial** (frequency-ranked wordlist, log-scaled rank; `preferRare` flips plain ↔ arcane; the weight is how hard the register pulls).
- The "scenic tour through cousin languages" is just a **prefer-language** affinity, not a mode.
- Affinities are **weighted peer-scorers** added to the navigator's planning score. (Mathematically, "attach to a space" = a peer affinity sharing that space's weight, so there's just one level: stackable peers.)

## 5. Behaviors — *how it moves* **[decided; built]**

The performance stage turns **one global progress into a per-element *local* progress**. This is exactly the `LocalProgress` field in the result model (§10). Built as `IBehavior` (a stack on `TextLerp`, applied in order): **Stagger** (cascading overlap), **Wave** (a soft completion front sweeps across), **Typewriter** (strict left-to-right), **Shuffle** (seeded random order).

- **NOT ours — external:** anything that just reshapes the single progress scalar over the whole timeline — `pingpong`, `bounce`, `cyclic`, `ease`, `reverse`, `delay`. vvvv's LFO/envelope/transition nodes drive the progress pin; we never reimplement them.

> Test: *can it be produced by reshaping the single progress scalar before Lerp?* Yes → external (host drives progress). No → internal behavior.

This is why `Wave`/`Shuffle`/`Typewriter`/`Fade` are **not a separate "effects" family** — they're behaviors; and the old whole-timeline ones simply leave the library.

## 6. Deep mixing **[decided]**

- Navigate a **weighted blend of spaces** at once: the navigator's distance is the weighted average of each space's distance, so the spaces *vote together on each step* and produce one coherent path (docs say "combine the judgment, not the finished output").
- The magic lives where spaces **agree** — cognates are exactly the words close in sound *and* spelling *and* meaning at once. A blend hugs that ridge.
- Requirement: every space must score **any** candidate, not just ones it proposed. (Cost note: deep-mixing Semantic needs embeddings over the whole vocabulary, not just a translation dictionary.)
- Faders may be animated over progress (start by sound, end by meaning).

## 7. Granularity & alignment **[decided; built except merge/split & reflow]**

- Text is a unit hierarchy: `document → blocks (paragraphs) → lines → words → characters`. **Granularity = which level the space's elements live at** — and only words/characters are navigable (no space lays out paragraphs); the levels above are **structural** and belong to alignment. **Built:** TextLerp parses both texts into blocks (separated by blank lines) → lines, aligns each level with the same Needleman–Wunsch machinery (substitution cost = normalised edit distance between the units' texts), and a count mismatch at any level appears/disappears a whole unit *of that level* — an extra line types in as a line, an extra block as a block, and its separators come and go with it. Works identically at word and character granularity. Line endings are normalised (CRLF/CR → LF); rendering settles to single spaces / `\n` / `\n\n`.
- One shared **alignment** component pairs source units with target units → **tracks**. A track = `(source-or-∅, target-or-∅, positions)`. A track is a journey with possibly-empty endpoints, so **paired / appear / disappear are one shape** (appear = empty source, disappear = empty target; empty-endpoint tracks use a simple entrance/exit behavior).
- **Punctuation [decided]: decoration, not a unit.** No space can lay out a comma, so punctuation never journeys — it rides its word: `"cat,"` splits into core `cat` (which journeys and aligns — `cat,` pairs with `cat`) plus decoration that switches from the source's to the target's at the element's halfway point. Word-internal marks (apostrophes, hyphens, combining marks) stay in the core; an all-decoration token (em-dash, emoji) is its own core.
- **Matching:** `ordered` (Needleman–Wunsch, preserves order; default) vs `free` (reorder; opt-in). Substitution cost is pluggable — equality, or a space's distance (pair by similarity).
- **Newlines:** structural by default; content-flow (reflow) opt-in.

**[open]** many-to-one / one-to-many merge-split (`I'm→I am`); the reflow (content-flow) mode; exact whitespace preservation (indentation survives only at character granularity).

## 8. Targets, routes, wanderer **[routes built; wanderer deferred]**

- **The target is a scorer** (the keystone seam): `WordGoal` aims at a word; an open `WandererGoal` has no pull. The navigator never assumes the target is a word — it just asks for "remaining" cost.
- **Route** — an ordered list of anchor words the path must hit. A→B is two anchors; waypoints are extra anchors. (A route parameter, not a space.) **Built end-to-end:** `Route.Via` at the navigator, and a `waypoints` parameter on `TextLerp` — every *travelling* pair detours through the waypoints in order; identical pairs and appear/disappear tracks stay put.
- **Extrapolation past 1** = the wanderer kicking in past the endpoint; **progress** then means distance travelled, not start→end.
- Build A→B first; keep the goal-as-scorer seam so condition-targets / wanderer come cheap.

## 9. Resolution / step count **[decided model; tuning open]**

Three distinct knobs: **path length** (emerges from stride; also requestable via densify/subsample — `≈ smoothness`), **frame sampling** (free; can't exceed path length), **sub-step lerping** (run an inner character space between consecutive path words for smoothness beyond the word count).

## 10. Result model **[decided]**

- Top level: **`Text`** and **`Progress`** first-class.
- Plus a **type-keyed bundle of components**, each injected only by whatever produced it:
  - **CoreResult** — always present; per-character `CharacterCell` (char, origin = source/target/invented, `LocalProgress`, source/target index). *Behaviors (§5) write LocalProgress here.*
  - **LanguageResult** — per-word language + char range; attached when a language-aware space (`ILanguageAware`, e.g. Semantic over a multilingual pack) is in the mix.
- **Honest absence** (component missing, not a fake default). **Predictable** (≈1:1 between what you plug in and what you get back). Access by concrete type (`Get<T>()`), each a flat list at its native granularity with an index map back to characters.
- **[future]** an *agreement* component (per-word: how strongly the mixed spaces concurred + dominant space — the cognate-ridge signal). Designed, not yet computed by anything, so it does not exist in code.

## 11. Lexicon pipeline **[decided; partly built]**

```
formats (ipa-dict, CMU, Hunspell, MUSE, embeddings, word lists)
  → parsers (one per format, inside PackBuilder)
  → annotated lexicon: word = { text, language, ipa?, embedding?, frequency?, ... }
  → per-space indexes (precomputed neighbour graphs)
  → navigation
```

Each space/affinity reads only the annotation it needs (Phonetic→ipa, Semantic→embedding, brevity→length, frequency-affinity→frequency). A space is unavailable for a word lacking its annotation.

**Semantic data — built.** Source: **ConceptNet Numberbatch** cross-lingual word embeddings — all languages share *one* vector space, so cross-lingual cosine works directly. **License: CC BY-SA 4.0** (attribute Luminoso Technologies; share-alike binds the **data derivative** — a subset/index/pack counts — not the code, so the code stays MIT). Fallbacks surveyed: fastText aligned vectors (CC BY-SA 3.0), Wiktionary/kaikki or PanLex (CC0) translation pairs, OMW (Apache-2.0).

**The pipeline as built (the `tools/PackBuilder` CLI; see docs/DATA.md):** per-language vocabulary curation (frequency top-N ∩ lemma filter — inflected forms of another word never enter the data; a form that is also a lemma survives) → Numberbatch load with **language priority** (same-spelling collisions across languages resolve deterministically to the first-listed language; words keep their language code) → IVF nearest-neighbour index → one binary **`.sempack`** (v2). Runtime = `SemanticSpace.Load(pack)`, ~1–2 s. **The pack defines the traversable vocabulary**: an English pack gives monolingual journeys; a multilingual pack lets journeys roam across languages. Word *quality* is a data decision — the engine never stems or filters vocabulary.

## 12. Packaging **[decided; built]**

**One assembly: `VL.TextInterpolation`** (project `src/VL.TextInterpolation/`, MIT) — the model, all spaces (character + Orthographic/Glyph/Phonetic/Semantic), navigator, behaviors, alignment, result. The earlier Core/Phonetic/Semantic *assembly* split was abandoned: vvvv loads each referenced C# project in its own context, so a separate add-on assembly dragged in its own copy of Core → two distinct `ISpace` types → cross-package spaces couldn't connect to a Navigator. One assembly = one `ISpace`.

**Data stays separate and optional** (gitignored `src/Data/`, per-dataset licenses — see docs/DATA.md): IPA dictionaries for Phonetic, Numberbatch-derived `.sempack`s for Semantic (CC BY-SA), wordlists/lemma lists for pack building. The modularity moved from *assemblies* to *data*: a space without its data is simply inert.

## 13. Performance **[decided principle]**

Real-time lerping between two multi-paragraph poems at 60fps+ is achievable because **planning is one-time and performing is per-frame.**

- **The plan is an immutable artifact keyed by `(from, to, navigator-config)`** — tokenize, align, and find every track's route once, when the text or sense-mix changes. This is the only expensive work (graph search / neighbour queries); it is cacheable and can run async (show source text until ready).
- **Per-frame work only samples the plan** — distribute global progress into per-element local progress (behaviors), index each precomputed path, stitch the string + cells. O(characters) arithmetic, sub-millisecond for hundreds of chars. So **scrubbing progress 0→1 is free.**
- **Animating progress is free; animating the sense-mix (the faders), the words, or the dials re-plans** (different inputs → different paths) — throttle or recompute-on-release for live fader moves.
- **Sampling is distance-paced:** each path word holds the screen in proportion to how far its step actually travels (arrival times from the mixed distance), so dense clusters don't rush and big leaps don't linger.
- **Measured (2026-07):** `.sempack` load ≈ 1–2 s for 100k words (vs ~90 s raw-text preprocess — hence packs). Gradient plans in low ms per leg (one full projection scan of 100k × 300-dim). Walk at beam 8 ≈ 100–200 ms per hard leg over ~45k words. Phonetic graph build 1.88M words ≈ 9 s total (parallel vectors + list-based bigram index; a serialized phonetic pack is future work).
- **GPU**: the lerp logic stays on CPU (graph search is a poor GPU fit, and it's one-time anyway). The GPU's job is glyph rendering — and the per-character result (`LocalProgress`, origin, language, agreement) is exactly the per-glyph instance data a shader consumes (fade / scale / slide / color / glow-on-cognate). CPU emits the table; the shader makes it move.

## 14. Naming **[locked]**

**Element · Space · Navigator · Affinity · Behavior**, plus **TextLerp** (the public entry point — the lerp is the founding analogy and is not to be renamed). "Space" = the layout (its original color-space meaning); no "sense", no "WordSpace", no "NavigationSpace". Travel modes are **Walk** and **Gradient**; a space with coordinates is an **ICoordinateSpace**; **Drift** is the one straying dial, read per mode. The whole-timeline progress shapers (bounce/pingpong/ease…) are *not* library types — they drive the progress pin from vvvv.

## 15. Open / next

- **[open]** alignment merge/split (`I'm→I am`), reflow default, punctuation rule (§7); scoring default tuning (§3).
- **[open]** computing the agreement signal for a future agreement component (§10) — the cognate-ridge detector.
- **[open]** gradient refinements: an absolute off-line cap (a hard "corridor" for antipodal pairs), arc (slerp) instead of chord sampling.
- **[open]** phonetic chart refinements: voicing/place features per phoneme (b vs p currently identical), tri-gram context.
- **[open]** a shared affinity-penalty scale across travel modes — Walk adds penalties to Stride·d², Gradient to raw d, so one weight bites differently per mode (§3, §4).
- **[open]** data/perf runway: HNSW upgrade for Propose recall/speed, a serialized phonetic pack (~9 s build → ~2 s load), per-language packs generated in one PackBuilder run, sub-step character lerping between path words (§9).
