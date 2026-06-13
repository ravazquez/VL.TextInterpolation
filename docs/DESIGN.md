# VL.TextInterpolation — Design Direction

**Status:** working draft, captured 2026-06-12 (scoring model added same day). This is a *living* document — a snapshot of a brainstorming direction, not a spec. Sections are marked **[decided]**, **[deferred]** (agreed in principle, build later), or **[open]** (still to work out).

---

## 0. One-paragraph summary

A text-interpolation library for vvvv gamma. The core metaphor is **"color spaces, but for text"**: lerp between two strings, and a pluggable **space** decides what the in-between looks like. The deeper model that emerged: a word-level interpolation is really **navigation through a graph of real words** — a navigator moving step by step from a start toward a target, where what you plug in controls *what it pays attention to when it picks its next step*. Plain A→B lerp is just the simplest case of that navigation.

---

## 1. Core idea & the central reframe **[decided]**

- A **space** is a strategy for producing the in-between states of `from → to` at a given progress. (AsciiSpace, ShuffleSpace, Phonetic, Semantic, …)
- For the *word-traveling* family (phonetic / semantic / spelling), interpolation = **walk a graph of real words** from `from` to `to`, choosing each next word by some notion of closeness.
- "Multilingual" is **not a space** — it's an *emergent property*: it happens whenever the vocabulary you're navigating spans more than one language. Same algorithm, bigger map. (This corrects the old `MultilingualSpace`, which had the taxonomy inverted.)

## 2. Granularity & alignment **[decided; minor parts open]**

- Text is a **unit hierarchy**: `document → paragraphs → lines → words → characters` (separated by blank line / newline / space). **Granularity = the level you enter the hierarchy at**; recursion cascades downward. "Word" = align words as units (each recursing to characters); "Line" = align lines (recursing line→word→char).
- A space **declares which entry levels it supports**; a mix shares one. **Character is the finest, always-present unit** (output is always a string of characters; coarser units are groupings).
- **One shared, recursive alignment component** runs at every level. Its only job: **produce tracks.** A track = `(sourceUnit or ∅, targetUnit or ∅, sourcePosition, targetPosition)`.
  - **A track is a journey with possibly-empty endpoints:** morph = `interp(s,t)`, disappear = `interp(s,∅)`, appear = `interp(∅,t)`. This collapses all the duplicated padding / appear / disappear logic each old space reinvented.
  - **Empty-endpoint tracks use a simple, pluggable entrance/exit space** (fade-in / type-in / grow), not the heavy morph space — so "how things appear" becomes a creative knob.
  - **Recursion:** a word-track is filled by a space (which may be a navigator word-journey, or recurse to char alignment); a line-track recurses to words; a paragraph-track to lines.
- **Count mismatch at any level** (3 lines→5, 2 words→3, `cat`→`scat`) = appear/disappear tracks at that level. Line/paragraph counts change *emergently* as those tracks finish — no separate count-morphing.
- **Positions interpolate per level** (words: x within a line; lines/paragraphs: y). Reordering and collapsing space are position-interpolation. Reorder is mainly **rendering metadata** (spatial renderers slide sprites); for plain-string output, settle to target order.
- **Matching strategy** — `ordered` (sequence-align, preserves order; **default**, right for chars and same-language) vs `free` (bipartite assignment, allows reorder; opt-in for cross-language).
- **Matching cost** — positional (default) or **driven by a space's distance** (pair by similarity); the matching metric *can differ* from the morph metric (pair by meaning, morph by sound).
- **Newlines / paragraph breaks: structural by default** (stable, lines morph as wholes) vs **content-flow opt-in** (newlines become movable tokens; words reflow across breaks). Same question as punctuation — separator = invisible structure vs participating token. Parser records separator positions either way so output reassembles.
- **Timing / stagger** is a separate reusable layer — lift WordSpace's (`SettleOrder` × `Spread` × activation/settle windows); it also schedules appear/disappear ("disappear early, appear late").

**[open]** many-to-one / one-to-many (merge/split: `I'm→I am`, `good morning→buongiorno`) — design tracks to allow multiple endpoints, but v1 = 1:1 + appear/disappear; the reflow default; the punctuation-as-unit rule.

## 3. Spaces — the landscape **[decided]**

A space's fundamental job is to **measure distance** between two words and to **propose neighbors**:
1. **Propose** candidate next-words ("words near this one, by my sense"). At least one space in a mix must do this.
2. **Measure** the distance between *any* two words handed to it — including pairs it did not propose. This is the key contract: in a mix, every space must be able to rate every candidate.

The space does **not** decide the step-vs-progress balance — that's the navigator (§6). The space only defines the *landscape* (how far apart words are); the navigator decides the *route* across it.

**Data cost worth flagging:** for semantic to measure the distance to an arbitrary candidate like "dove", it needs a meaning vector for "dove" — i.e. embeddings over the whole vocabulary, not just a translation dictionary. Deep-mixing semantic is a bigger data commitment than semantic alone.

## 4. Affinities — weighted peer-scorers **[decided]**

- An **affinity** expresses a preference over candidates: brevity, prefer-common, prefer-a-letter (or avoid one), rhythm/syllables, prefer-a-language.
- It **only scores, never proposes** (shortness can't suggest neighbors; it can only re-rank).
- The old "scenic tour through cousin languages" is just a **prefer-language affinity**, not a special mode.
- **Affinities and spaces are the same kind of thing — scorers — evaluated together in the navigator's weighted sum.** The only difference: a space can also propose candidates.
- The earlier "attach to a space *or* the mix" idea **collapses**: attaching brevity to phonetic (weight 0.7) is mathematically identical to a standalone brevity affinity weighted 0.7. So there are no two levels — just **peer scorers, each with its own weight**. "Attach to a space" survives only as optional UI sugar that *couples* an affinity's fader to a space's fader. (The one case that would need true per-space attachment is **provenance** — "only penalize candidates phonetic proposed" — exotic, noted, not built.)

## 5. The mixer **[decided / partly open]**

- **Deep mix** (the interesting one): every space measures every candidate, the navigator weighted-sums those distances, picks the winner, steps. Produces **one coherent path**. Only works among spaces sharing the word-navigation engine.
- **Shallow mix**: each space runs to completion producing its own output string, then composite the outputs. Works for any spaces but tends to mush. (Today's `BlendSpace`.)
- **Two mixers**, each accepting only compatible spaces; a space declares which it supports (interface), so vvvv only lets you plug the right things in.
- **Precompute per-space, combine live.** The phonetic distance love↔dove never changes (precompute/cache it). The mixed score depends on fader positions that move every frame (cannot precompute). So precompute each space's neighbor graph / distances; the navigator combines ingredients at query time.

## 6. The navigator & scoring **[decided model; tuning open]**

The **navigator** is the search loop that runs the journey. Spaces are the landscape; the navigator decides the route. At each step it scores every candidate, picks the lowest, steps there, and repeats until it reaches the target or runs out of budget.

```
score(candidate) =  step(current, candidate)          // smoothness  — uses mixed distance
                 +  remaining(candidate, target)       // progress    — uses mixed distance
                 +  Σ affinity_j weight_j · penalty_j(candidate)
```

Everything — spaces and affinities — are weighted scorers summed here. So **the journey's feel is controlled by navigator-level config, shared no matter which spaces are plugged in.**

**Two independent dials (not one knob):**

- **Stride** — penalizes / caps how big a single step can be. Small-vs-big.
- **Drift** — gates how much a step is allowed to *not* head toward the target. Direct-vs-meandering. ("Drift" = going against the grain, away from the straight line.)

A single balance knob (just weighting step vs progress) only reaches the **diagonal** — it couples "small = wandering" and "big = direct." Two separate mechanisms are needed to reach all four corners:

| | **Low drift** (heads at target) | **High drift** (free to wander) |
|---|---|---|
| **Short stride** | smooth, efficient crawl — the classic clean morph *(default)* | organic ramble, scenic detours, still arrives |
| **Long stride** | fast, abrupt beeline | chaotic hopping |

**Drift has a functional floor, not just a taste range:** demand that *every* step strictly progresses and the navigator can **dead-end** in a local valley (a word whose every small neighbor is farther from the target, though a path exists via a brief sideways move). A little drift is *required* for the search to work; above that minimum it's aesthetic.

**Performance / quality knobs** (the "configurable at cost of performance" levers): **beam width** (how many candidate paths kept alive — wider = better routes, slower) and **step budget** (hard cap on path length).

**Graceful arrival:** include the **target itself as a candidate every step** — as you get close its score wins naturally and you land on it; as the budget runs low, bias toward it so you always arrive (a too-tight budget forces a final big jump — that's the tradeoff).

**Default feel:** short stride + low drift (smooth efficient crawl), everything dialable toward the weirder corners.

**Bonus that falls out** *(deferred)*: because `step` and `remaining` are separate terms, they need not use the same metric — "small **sound** steps but head toward the target's **meaning**" is legal, and naturally hugs cognate-like paths (sound-smooth while meaning-converging).

## 7. Routes (generalized waypoints) **[decided]**

- Generalize `from`/`to` into a **route: an ordered list of anchor words** the path must hit; the navigator fills the gaps between consecutive anchors using the connected space/mixer.
- `[love, home]` = today's A→B. `[love, ghost, home]` = a waypoint. A waypoint is therefore **a parameter of the operation** (a `Via` input on the Lerp node), not a space/affinity/mixer.
- **Principle:** generalize when you have the *second* concrete example, not the first. From/to + via-points = two examples, so the route abstraction earns itself. A full constraint language (avoid-this, stay-within-that) does not yet have two pulls on it → noted, not built.

## 8. Targets as scorers — extrapolation & wanderer **[deferred build; shapes one seam now]**

- **Keystone insight:** the *destination itself is just a scorer*. "Reach home" = the scorer "distance to home = 0". A condition like "reach where Agreement≈X and Language≈French" is also a target — a set of property scorers. A fixed word is the simplest target.
- So spaces, affinities, **and the target** all unify as scorers; a journey = "from a start, step by step, minimize the combined scorer." The **wanderer mode is literally §6's loop with the `remaining` term removed** — no target, so the route is driven by stride + drift + affinities alone.
- **Extrapolation past 1** (or below 0): once a fixed target is reached there's no gradient left, so continuing = **wandering onward from the endpoint** under the remaining scorers. Extrapolation *is* the open-ended mode showing up past the endpoints.
- **Progress redefinition:** with no fixed endpoint, "progress 0→1" can't mean start→end; it becomes *distance / steps travelled*.
- **Build decision:** ship A→B first, but **model the destination as a goal-scorer** (with "distance to word B" as one implementation). Honor that single seam and condition-targets, extrapolation, and wanderer mode cost almost nothing to add later.

## 9. Resolution / step count **[decided model; tuning open]**

Three distinct knobs — do not conflate:
1. **Path length** — how many real intermediate words the route contains. Mostly **emerges from stride** (short stride → many small steps → long path); can also be **requested explicitly** and honored via **densify** (fill big gaps) / **subsample** (thin a long path), both already in `PhoneticGraph`. *Path length ≈ smoothness.* Cost: more search = slower.
2. **Frame sampling** — how finely you read a found path as progress goes 0→1. Free, but cannot show more distinct words than the path has.
3. **Sub-step morphing** — to get smoothness *beyond* the word count, run an inner character-level space between consecutive path words (`dove`→`cove`). The "nest a space inside a space" idea.

## 10. Result / metadata model **[decided]**

- Top level: **`Text`** and **`Progress`** stay first-class (the dead-simple path is one pin).
- Beyond that, the result is a **type-keyed bundle of result-components**, each *injected by whatever produced it*:
  - **CoreResult** — always present; per-character: `Character`, `State` (from source / from target / invented), `LocalProgress`, `SourceIndex`/`TargetIndex`.
  - **LanguageResult** — present only when a language-aware space ran.
  - **AgreementResult** — present only when a mixer ran (e.g. how strongly the spaces concur; which space dominated).
  - …new spaces inject new component types without touching the core.
- **Honest absence, no fake defaults:** a component is simply *not in the bundle* if nothing produced it (not an empty `""` polluting every row).
- **Predictable:** near 1:1 between what you plugged in and what components you get back.
- **Access (vvvv):** typed getter nodes (`Get AgreementResult [Result]` → the component, or nothing). Each component is a **flat spread at its native granularity**; the set of getter nodes is the discoverable menu. No nested foreach.
- **Multi-granularity linkage:** components at different granularities (CoreResult per-char, LanguageResult per-word) carry an index map back to characters (word N owns chars 12–16), so aligned spreads can be zipped without syncing pain.

> "Agreement" and "language journey" are not special features — they're just components a mixer / language-aware space happens to inject.

## 11. Lexicon pipeline **[decided; partly built]**

```
various formats        parsers           annotated lexicon (common)      per-space indexes        navigation
(ipa-dict, CMU,    →  (extensible,  →    word = { text, language,    →  (precomputed         →
 Hunspell, MUSE,       pluggable)         ipa?, embedding?,              neighbor graphs)
 embeddings, lists)                       frequency?, ... }
```

- The "common format" is **not one flat thing** — it's a word entry that can carry several **annotations**. Each scorer reads only the annotation it needs (phonetic→`ipa`, semantic→`embedding`, brevity→length of `text`, frequency-affinity→`frequency`).
- A space is simply **unavailable** for a word lacking its annotation (no IPA → no phonetic for that word).
- The result's `language` metadata comes straight from the entry's annotation.
- **Already half-built:** the existing `IWordDictionaryProvider` (`CanLoad`/`Load`, pluggable providers) and `IpaDataLoader` (TSV/CMU/JSON/ipa-dict) are exactly the extensible-parser stage. This work is *centralizing* that, not starting fresh.

## 12. Packaging **[decided direction]**

- **Core** = the abstraction + character/word spaces + combinators + mixers + navigator + result model. Lightweight, no big data, deterministic. The thing to make great and easy to extend.
- **VL.TextInterpolation.Phonetic** = the IPA engine + its ~60 MB data, as an optional add-on so the data never burdens the core. (The data is currently *not in git* but bundled by the csproj — must be solved: download-on-demand / data package / git-lfs.)
- **VL.TextInterpolation.Semantic** = later, once there's a real data source (MUSE dictionaries for pairing, cross-lingual embeddings for scoring). The hand-curated cognate clusters / semantic frames of the old design were a *placeholder that grew teeth* — the architecture intuition (pairing ≠ morphing) was good, the data was fake.

## 13. Open questions / next

- **[mostly settled] Alignment** (§2) — recursive track model decided; remaining open: many-to-one/one-to-many merge/split, the reflow default, the punctuation-as-unit rule.
- **[open] Semantic deep-mix data** (§3) — embeddings over the whole vocabulary, not just translation pairs.
- **[open] Scoring tuning** (§6) — exact default stride/drift values, beam/budget defaults; the step-by-one-sense/aim-by-another bonus.
- **[settled] Naming** — kept "space" (parallels color space). Feel dials are **stride** + **drift**. Result parts are "components". No sub-word under "space".
