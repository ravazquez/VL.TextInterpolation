# VL.TextInterpolation — Design Direction

**Status:** working draft, last crystallized 2026-06-13. A *living* document — the design direction, not a spec. Sections tagged **[decided]**, **[deferred]** (agreed, build later), **[open]** (still to work out).

---

## 0. One-paragraph summary

A text-interpolation library for vvvv gamma. The founding idea is **"lerp text the way you lerp colors through different color spaces."** Taken literally: you have **elements** (colors, characters, words), a **space** lays them out in relation to each other (in however many dimensions), and moving between two elements through different spaces yields different in-betweens — exactly as interpolating two colors looks different in RGB vs LAB. A **navigator** does the moving.

---

## 1. The core model **[decided]**

Four nouns, and that's almost the whole thing:

- **Element** — the thing being laid out: a character, or a word. (The element kind is the granularity.)
- **Space** — *how elements are laid out in relation to each other.* The layout. Gives **distance** between any two elements and their **neighbours**. The same elements have many spaces (the 26 letters have an alphabet layout *and* an ASCII layout; the same words have a sound layout *and* a spelling layout *and* a meaning layout) — just as RGB and LAB are two layouts of the same colors.
- **Navigator** — *moves between elements through a space.* It does two jobs:
  - **plans the route** — *where it goes* (which elements form the path): built-in dials (stride, drift, beam, budget) + a stack of **affinities**.
  - **performs the route** — *how it moves* (how progress plays the path): a stack of **behaviors**.
- **Affinity** — biases *which* elements get chosen (brevity, prefer-language). Stackable. → planning.
- **Behavior** — shapes *how* the chosen path is performed over progress (stagger, wave, typewriter, shuffle). Stackable. → performance.

> **A space is the layout of elements. A navigator moves between them — planning the route with dials + affinities, performing it with behaviors.**

The crisp tests that keep the categories clean:
- *Space vs not* — "does it define how elements are laid out relative to each other?"
- *Affinity vs behavior* — "does it change **which** elements are on the path (affinity), or **how** the path is played (behavior)?"

## 2. Spaces **[decided]**

- A space is `ISpace`: **distance** between two elements (0 = same, 1 = far) + **propose** neighbours. Elements are strings (a character is a length-1 string), so one interface covers character and word spaces alike.
- **Character spaces** (1-D-ish layouts): Alphabet (letter order), Ascii (codepoint order), and room for Keyboard, glyph-shape, …
- **Word spaces**: Phonetic (sound), Orthographic (spelling), **Glyph (appearance — how words *look*)**, Semantic (meaning; deferred). Orthographic & Glyph share `WeightedEditDistanceSpace` — a dictionary-backed weighted edit distance with a pluggable per-character substitution cost (binary for spelling, glyph-shape distance for appearance via `GlyphSimilarity`, a curated Unicode-confusables table v1 / font-render later).
- The **element kind is the space's granularity** — a space declares whether it lays out characters or words.
- *Same elements → many spaces.* Picking the space is picking the layout you travel.
- **Old "spaces" that were really layout + movement fused:** `SplitFlap` = a *drum space* (cyclic character layout) + a *forward-only* planning constraint. `Alphabetic`-cycling = the alphabet space + adjacency stepping. The new model pulls layout and movement apart, so each is reusable.

## 3. The navigator — planning **[decided model; tuning open]**

At each step it scores candidates, picks the best, moves, repeats, until the goal is reached or the budget runs out.

```
score(candidate) = Stride · step(current, candidate)   // smoothness — mixed distance
                 + remaining(candidate, goal)           // progress   — mixed distance
                 + Σ affinity penalties
```

**Two independent dials** (one knob only reaches the diagonal of the table below; you need both):

- **Stride** — weight on step cost. Higher → smaller, smoother steps.
- **Drift** — how much a step may *not* progress toward the goal before it's rejected. 0 = strict beeline (can dead-end in a valley); raise it to wander and to escape dead-ends. (Drift has a functional floor, not just a taste range.)

| | **Low drift** | **High drift** |
|---|---|---|
| **Short stride** | smooth crawl *(default)* | scenic ramble, still arrives |
| **Long stride** | abrupt beeline | chaotic hopping |

**Perf/quality levers:** beam width (candidate paths kept; 1 = greedy today) and step budget (cap on path length). **Graceful arrival:** the goal is always offered as a candidate. **Default feel:** short stride + low drift.

## 4. Affinities — *where it goes* **[decided]**

- A preference that re-ranks candidates without proposing any (brevity, prefer-common, prefer-letter, prefer-language).
- The "scenic tour through cousin languages" is just a **prefer-language** affinity, not a mode.
- Affinities are **weighted peer-scorers** added to the navigator's planning score. (Mathematically, "attach to a space" = a peer affinity sharing that space's weight, so there's just one level: stackable peers.)

## 5. Behaviors — *how it moves* **[decided boundary; impl open]**

The performance stage turns **one global progress into a per-element *local* progress** (plus optional content perturbation). This is exactly the `LocalProgress` field in the result model (§10).

- **Internal behaviors** (need the per-element breakdown the library owns): `stagger` / settle-order, `wave` (phase by position), `typewriter`, `shuffle` (random glyphs mid-transition), `fade`. Stackable.
- **NOT ours — external:** anything that just reshapes the single progress scalar over the whole timeline — `pingpong`, `bounce`, `cyclic`, `ease`, `reverse`, `delay`. vvvv's LFO/envelope/transition nodes drive the progress pin; we never reimplement them.

> Test: *can it be produced by reshaping the single progress scalar before Lerp?* Yes → external (host drives progress). No → internal behavior.

This is why `Wave`/`Shuffle`/`Typewriter`/`Fade` are **not a separate "effects" family** — they're behaviors; and the old whole-timeline ones simply leave the library.

## 6. Deep mixing **[decided]**

- Navigate a **weighted blend of spaces** at once: the navigator's distance is the weighted average of each space's distance, so the spaces *vote together on each step* and produce one coherent path (docs say "combine the judgment, not the finished output").
- The magic lives where spaces **agree** — cognates are exactly the words close in sound *and* spelling *and* meaning at once. A blend hugs that ridge.
- Requirement: every space must score **any** candidate, not just ones it proposed. (Cost note: deep-mixing Semantic needs embeddings over the whole vocabulary, not just a translation dictionary.)
- Faders may be animated over progress (start by sound, end by meaning).

## 7. Granularity & alignment **[decided; minor parts open]**

- Text is a unit hierarchy: `document → paragraphs → lines → words → characters`. **Granularity = which level the space's elements live at**; recursion cascades down.
- One shared, recursive **alignment** component pairs source units with target units → **tracks**. A track = `(source-or-∅, target-or-∅, positions)`. A track is a journey with possibly-empty endpoints, so **morph / appear / disappear are one shape** (appear = empty source, disappear = empty target; empty-endpoint tracks use a simple entrance/exit behavior).
- Count mismatch at any level → appear/disappear tracks. Positions interpolate per level (reorder/collapse; mainly rendering metadata, settle to target order for plain strings).
- **Matching:** `ordered` (Needleman–Wunsch, preserves order; default) vs `free` (reorder; opt-in). Substitution cost is pluggable — equality, or a space's distance (pair by similarity).
- **Newlines:** structural by default; content-flow (reflow) opt-in.

**[open]** many-to-one / one-to-many merge-split (`I'm→I am`); the reflow default; punctuation-as-unit rule.

## 8. Targets, routes, wanderer **[deferred build; seam kept now]**

- **The target is a scorer** (the keystone seam): `WordGoal` aims at a word; an open `WandererGoal` has no pull. The navigator never assumes the target is a word — it just asks for "remaining" cost.
- **Route** — an ordered list of anchor words the path must hit. A→B is two anchors; waypoints are extra anchors. (A route parameter, not a space.)
- **Extrapolation past 1** = the wanderer kicking in past the endpoint; **progress** then means distance travelled, not start→end.
- Build A→B first; keep the goal-as-scorer seam so condition-targets / wanderer come cheap.

## 9. Resolution / step count **[decided model; tuning open]**

Three distinct knobs: **path length** (emerges from stride; also requestable via densify/subsample — `≈ smoothness`), **frame sampling** (free; can't exceed path length), **sub-step morphing** (run an inner character space between consecutive path words for smoothness beyond the word count).

## 10. Result model **[decided]**

- Top level: **`Text`** and **`Progress`** first-class.
- Plus a **type-keyed bundle of components**, each injected only by whatever produced it:
  - **CoreResult** — always present; per-character `CharacterCell` (char, origin = source/target/invented, `LocalProgress`, source/target index). *Behaviors (§5) write LocalProgress here.*
  - **LanguageResult** — per-word language + char range; only from a language-aware space.
  - **AgreementResult** — per-word agreement + dominant space; only from a mix.
- **Honest absence** (component missing, not a fake default). **Predictable** (≈1:1 between what you plug in and what you get back). Access by concrete type (`Get<T>()`), each a flat list at its native granularity with an index map back to characters.

## 11. Lexicon pipeline **[decided; partly built]**

```
formats (ipa-dict, CMU, Hunspell, MUSE, embeddings, word lists)
  → parsers (extensible; the IWordDictionaryProvider pattern already exists)
  → annotated lexicon: word = { text, language, ipa?, embedding?, frequency?, ... }
  → per-space indexes (precomputed neighbour graphs)
  → navigation
```

Each space/affinity reads only the annotation it needs (Phonetic→ipa, Semantic→embedding, brevity→length, frequency-affinity→frequency). A space is unavailable for a word lacking its annotation.

**Semantic data — chosen source (`SemanticSpace` now built; needs data dropped in):** for the meaning sense, use **ConceptNet Numberbatch** cross-lingual word embeddings — all languages share *one* vector space, so cross-lingual cosine works directly. **License: CC BY-SA 4.0** (attribute Luminoso Technologies; share-alike on derivatives; commercial use allowed). Handling: the embeddings / subset / neighbour index ship as a *separately-licensed CC BY-SA asset inside the `VL.TextInterpolation.Semantic` add-on* (with a NOTICE) — share-alike binds only the **data derivative**, not the code, so core stays MIT. A *subset or index counts as a derivative*, so it ships CC BY-SA too. Alternatives surveyed: **fastText aligned vectors** (44 langs, CC BY-SA 3.0) as a clean-license fallback; **Wiktionary/kaikki** or **PanLex (CC0)** translation pairs for the literal cross-language morph; **OMW (Apache-2.0)** if a permissive synonym/concept graph is preferred over vectors. (Embeddings are inherently share-alike; only the non-embedding sources are permissive.)

**SemanticSpace integration sketch:** loader (parse Numberbatch text) → **subset to top-N frequent words per language** (like ipa-dict; keeps it light, no need for millions of vectors) → store vectors → `SemanticSpace : ISpace` where `Distance(a,b)` = cosine distance and `Propose(word)` = nearest vectors. Brute-force cosine over the subset is fine for v1; an ANN index is the later upgrade. The subset + neighbour index *is* the per-space preprocessing (§13). Deep-mixable with Phonetic / Orthographic / Glyph — and the cognate ridge (sound+spelling+meaning agreeing) finally becomes computable.

## 12. Packaging **[decided direction]**

- **Core** = the model (spaces, navigator, affinities, behaviors, alignment, result) + character spaces. Lightweight, deterministic, no big data.
- **VL.TextInterpolation.Phonetic** = the IPA engine + ~60 MB data, optional add-on (data isn't committed — see docs/DATA.md).
- **VL.TextInterpolation.Semantic** = later. Source chosen: **ConceptNet Numberbatch** embeddings (CC BY-SA 4.0), bundled as a separately-licensed asset (see §11).

## 13. Performance **[decided principle]**

Real-time morphing between two multi-paragraph poems at 60fps+ is achievable because **planning is one-time and performing is per-frame.**

- **The plan is an immutable artifact keyed by `(from, to, navigator-config)`** — tokenize, align, and find every track's route once, when the text or sense-mix changes. This is the only expensive work (graph search / neighbour queries); it is cacheable and can run async (show source text until ready).
- **Per-frame work only samples the plan** — distribute global progress into per-element local progress (behaviors), index each precomputed path, stitch the string + cells. O(characters) arithmetic, sub-millisecond for hundreds of chars. So **scrubbing progress 0→1 is free.**
- **Animating progress is free; animating the sense-mix (the faders) re-plans** (different weights → different paths) — throttle or recompute-on-release for live fader moves.
- **GPU**: the morph logic stays on CPU (graph search is a poor GPU fit, and it's one-time anyway). The GPU's job is glyph rendering — and the per-character result (`LocalProgress`, origin, language, agreement) is exactly the per-glyph instance data a shader consumes (fade / scale / slide / color / glow-on-cognate). CPU emits the table; the shader makes it move.

## 14. Naming **[locked]**

**Element · Space · Navigator · Affinity · Behavior.** "Space" = the layout (its original color-space meaning); no "sense", no "WordSpace", no "NavigationSpace". `ISpace` carries distance + neighbours over characters or words. The whole-timeline progress shapers (bounce/pingpong/ease…) are *not* library types — they drive the progress pin from vvvv.

## 15. Open / next

- **[open]** the unified public surface for invoking a navigation (navigator over a space-mix) vs a character space — and how `Lerp` returns a `TextResult`.
- **[open]** alignment merge/split, reflow default, punctuation rule (§7); scoring default tuning (§3); semantic deep-mix data (§6).
- **[scaffolded, pending rename]** engine spine, result model, ordered alignment, OrthographicSpace, PhoneticWordSpace — to be renamed onto the §13 vocabulary (`IWordSpace → ISpace`, `PhoneticWordSpace → PhoneticSpace`).
