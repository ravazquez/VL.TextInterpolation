# VL.TextInterpolation — Design Direction

**Status:** working draft, last crystallized 2026-10-14. A *living* document — the design direction, not a spec. Sections tagged **[decided]**, **[deferred]** (agreed, build later), **[open]** (still to work out).

---

## 0. One-paragraph summary

A text-interpolation library for vvvv gamma. The founding idea is **"lerp text the way you lerp colors through different color spaces."** Taken literally: you have **elements** (colors, characters, words), a **space** lays them out in relation to each other (in however many dimensions), and moving between two elements through different spaces yields different in-betweens — exactly as interpolating two colors looks different in RGB vs LAB. A **navigator** does the moving.

---

## 1. The core model **[decided]**

Five nouns, and that's almost the whole thing:

- **Element** — the thing being laid out: a character, or a word. (The element kind is the granularity.)
- **Space** — *how elements are laid out in relation to each other.* The layout. Gives **distance** between any two elements and their **neighbors**. The same elements have many spaces (letters have an alphabet layout *and* an ASCII layout; the same words have a sound layout *and* a spelling layout *and* a meaning layout) — just as RGB and LAB are two layouts of the same colors.
- **Navigator** — *moves between elements through a space.* It does two jobs:
  - **plans the route** — *where it goes* (which elements form the path): a **travel mode** with its own settings (Walk = neighbor steps — drift, paths explored; Gradient = the straight line through a space's coordinates — drift; each space has its own, and the journey travels the way of the space counting most), each space's **options** (max steps, min gap) + its stack of **affinities**.
  - **performs the route** — *how it moves* (how progress plays the path): a stack of **behaviors**.
- **Affinity** — biases *which* elements get chosen (length, rarity, prefer-language). Stackable. → planning.
- **Behavior** — shapes *how* the chosen path is performed over progress (stagger, wave, typewriter, shuffle). Stackable. → performance.

> **A space is the layout of elements. A navigator moves between them — planning the route with options + affinities, performing it with behaviors.**

The crisp tests that keep the categories clean:
- *Space vs not* — "does it define how elements are laid out relative to each other?"
- *Affinity vs behavior* — "does it change **which** elements are on the path (affinity), or **how** the path is played (behavior)?"

**An image that helps (an analogy, not a term):** think of the navigator as a creature walking from A to B. Each space you give it is like a **sense** — a sense of sound, of spelling, of look, of meaning — and a space's weight is how much the creature trusts that sense; give it more spaces and it perceives more at once. Affinities are its tastes; how many steps it takes and how far it may drift are its gait. The space itself is the landscape and is never called a sense: the sense is only the creature's grasp of it.

## 2. Spaces **[decided]**

- A space is `ISpace`: **distance** between two elements (0 = same, 1 = far) + **propose** neighbors. Elements are strings (a character is a one-character string), so one interface covers character and word spaces alike.
- Some spaces have **coordinates** (`ICoordinateSpace`): every element also has a *position*, not just pairwise distances. Semantic places words by their embedding vectors; Phonetic by a **feature track** (every word has coordinates — unknown words get them from the same fallback transcription that scores them, so sound-gradients never hit an endpoint without coordinates). Coordinates are what enable Gradient travel (§3).
- **Sound is one inventory** (`Phonemes`): every IPA symbol the packs write is described once — a consonant by place, manner and voicing, a vowel by height, backness and rounding, both by their marks (palatalized, labialized, nasal, long, r-colored) — and the distance and the coordinates both read it. The **phonetic distance** is an edit distance over phonemes in which replacing a sound costs its articulatory difference. The **phonetic coordinates** read a word's phoneme features at six evenly spaced points along it (each point blends the phonemes around it), plus its shape (length, share of vowels, syllables); the features are scaled — fitted by least squares over every pair of sounds in the inventory — so that the straight line between two sounds is as long as replacing one with the other costs. So the coordinates agree with the distance: about 4 of a word's 10 nearest in coordinates are among its 10 nearest by sound (the earlier coordinates, an order-free bag of sound classes, managed 2), and the word halfway between two words lies between them by sound in 84–92% of pairs, in every language. **A sound gradient morphs**, a sound or two at a time (summer → simmer → sinner → sender → centre → winner → gunter → wonder → winter; black → blech → fleck → cluck → clutch → klutz → quake → quite → white); **Walk** takes the fewest near-single-sound edits (night → nice → life → live → love; whisper → twister → sister → cinder → sunder → thunder; PathsExplored ~16, MinGap ~0.02). The coordinates also find what the sound space proposes: the readings sharing the most pairs of neighboring sounds, plus the readings nearest in coordinates, ranked by the exact distance — about 95% of a word's 24 truly nearest sounds (the earlier letter-pair lookup, capped in alphabetical order, found two thirds). A space may also be **language-aware** (`ILanguageAware`): it knows which languages each element belongs to and feeds the per-word languages of the result (§10).
- **Spaces are named by the adjective that completes "___ distance"** — the kind of closeness they measure.
- **Character space — `Ordinal`:** characters along an order, closeness = how far apart they sit in it. Created by naming the order: `Ordinal.Alphabet(language)` (built in for every supported language — the language's own letters in alphabetical order, each marked letter right after the letter it marks: ñ after n, ä after a, é after e; Russian has its 33 letters; no default, so no language is privileged), `Ordinal.Ascii()` (printable ASCII), `Ordinal.Unicode(from, to)`, `Ordinal.Sequence(characters)` (any order — e.g. a split-flap drum). A character's position along its order is its coordinate, so characters travel by Gradient and MaxSteps says how many a journey passes, evenly spaced; an alphabet's capitals share their letter's position, a hair to one side, so a journey keeps the case it starts and ends with. A character outside the order stays put. Room for a keyboard layout (a 2-D neighborhood rather than an order).
- **Word spaces:** **Orthographic** (spelling), **Visual** (look — how words *look*), **Phonetic** (sound — coordinates, language-aware), **Semantic** (meaning — coordinates, language-aware). Orthographic and Visual share an internal edit distance over a vocabulary and differ only in what replacing a letter costs: always the same for spelling; cheap for look-alike letters for Visual — in every language: a marked letter looks almost like its base (é ≈ e, ё ≈ е), script twins look the same (Cyrillic а о р с ≈ Latin a o p c), plus a curated table of look-alike shapes (o↔0, b↔d, ш↔щ, п↔n…); letters rendered in a font, later.
- The **element kind is the space's granularity** — a space declares whether it lays out characters or words.
- *Same elements → many spaces.* Picking the space is picking the layout you travel.
- **Old "spaces" that were really layout + movement fused:** `SplitFlap` = an Ordinal *sequence* that wraps around (the drum) + a *forward-only* planning constraint. Alphabet cycling = the alphabet order + neighbor stepping. The model pulls layout and movement apart, so each is reusable.

## 3. The navigator — planning **[decided; built]**

Two **travel modes**, **each space with its own** (`SpaceOptions.Mode`, a `Walk` or a `Gradient`, each carrying the settings only it uses): meaning and characters follow the line through their coordinates (a character's coordinate is its position along its order); sound, spelling and look walk. A journey travels the way of the space counting most in the mix (among equals, one that draws a line leads); a space without coordinates always walks. Sound walks because halfway between two words' sounds lies no word: a line through sound hops between unrelated sounds mid-journey (blind, 90 pairs, 2026-10-31: walk 4.0 of 5, 80% rated good; line 2.6, 2%; the walk better in 77 pairs, in every language) — the line stays available as a sound texture.

**Walk** — step through neighbors, judged by the mixed distance. A beam search (default width 8) keeps the most promising partial paths alive so it can route around local dead-ends instead of jumping. Works in every space — it needs only distances and proposals.

```
step cost  = (Σ weight × step ÷ scale, per space)²       // against each space's own scale; many small steps beat one jump
path score = Σ step costs + remaining(head, goal)        // + per step, its affinity penalty beyond the best candidate's
```

**Gradient** — draw the straight line from A to B through a space's coordinates, project *every* element onto it (t = its true progress along the axis, off-line = how far it sits from the line), mark a waypoint's place every 1/MaxSteps of the way (MaxSteps of the space that draws it — so at most MaxSteps even steps), and keep a near-the-line candidate pool around each place, the words within half a step of it (width set by Drift; among words equally near the line, the one nearest its place). The path is then the **advancing chain** through that corridor: a dynamic program picks at most one word per segment such that, **once the journey has left its start, every waypoint sits strictly closer to the goal (mixed distance) than the one before** — no in-and-out wobble, no stepping away and coming back, and a route never revisits its own earlier words. Leaving the start is free: the start anchors the line, it is not a waypoint (requiring the first waypoint to beat the start would collapse close pairs like king → queen into a single jump). Among advancing chains, the most waypoints win (a journey covers its span — it is deliberately not a shortest path), with mixed path length + affinities breaking ties. Endpoints without coordinates fall back to Walk.

**A travel mode's own settings** — each mode carries only what it uses, so no setting sits where it does nothing; the journey uses the settings of the space that leads it (a journey whose line cannot be drawn, an endpoint without coordinates, walks with its leading space's Walk, or a Walk's own):

- **Walk · Drift** — *permission to stray from the goal*: how much farther from the goal (0–1 distance) a step may end up than where it started (0 = strict beeline, can dead-end; default 0.1 steps around one).
- **Walk · PathsExplored** — how many paths the walk explores side by side before committing (a beam search). 1 = greedy; 8 default; 32–64 for one important lerp.
- **Gradient · Drift** — *permission to stray from the line*: how much farther from the line than the closest element a waypoint may sit (0 = the closest; default 0.1 = up to 10% farther, so a smoother chain or the affinities' choice can win).
- There used to be one Drift for the journey, read per mode; with the travel mode a space's own, each mode got its own (2026-10-31), the same idea in each — how far the journey may stray from its most direct course — measured the way that mode travels.

**Words to avoid** (the navigator's `Avoid`, a `Profanity` — each language's vulgar words and slurs, built from Wiktionary's tags; docs/DATA.md): a journey never passes one on the way, in any space or mix, line or walk — a walk never steps onto one, a line never takes one into a waypoint's pool — while it may still start or end on one. One list for the whole journey, not one per space: a word is profane whichever space proposes it (in a meaning + sound mix, sound could otherwise still bring *merda* in). A word is profane in its own language only (French *con*, not Spanish *con*, "with"), judged against the languages the mix knows the word in.

**Each space's options** (`SpaceOptions` — one per space in the mix, so a space and its settings travel together and no list has to line up with another; a setting left empty is the space's own):

- **Weight** — how much the space counts in the mix.
- **Mode** — how a journey travels when this space counts most in the mix: a Gradient or a Walk, with its settings (above).
- **MinGap** — how close two elements of a journey may be in this space: no two of them, nor an element and the start or goal, are closer (the goal itself is always allowed) — so meaning keeps near-duplicates (cat → cats) and translations (perro, dog: distance 0) out, even in a mix with spelling. It used to be called MinStep, which named only one consequence: no step is that small.
- **MaxSteps** — *the pace*: the most steps a journey takes, the arrival included — at 5 a journey moves at most 5 times and passes at most 4 elements on the way; at 1 it goes straight from start to goal. Gradient (the space that draws the line): the steps come out even — characters a → z take one letter a step at 25 (every letter), five at 5 (a → f → k → p → u → z); meaning passes more words the more steps (war → warring → peace at 2; war → warring → peacekeeper → peacemaker → peace at 4; ten words at 13). Walk (a mix allows as many as its most generous space): a walk takes the smallest steps the space offers — spelling light → flight → flighty → flirty → flirt → dirt → dirk → dark — and fewer allowed steps make them bigger (at 2: light → delight → dark); past the length of its natural ladder, more steps add nothing: a walk does not wander to fill its steps — Drift lets it.
- There is **no step-size setting**. A walk weighs each step by its size squared against the space's own scale (fixed: 0.6 in the word spaces, where a walk settles on steps of about 0.18 — a letter or a sound; one character along an order) against the distance it still has to go. A per-space *Stride* used to set that scale; studied 2026-10-24, it did nothing in Gradient, barely changed spelling walks where it worked (16 pairs, stride 0.3 → 67 words between, 0.6 → 69, 1.0 → 59) and broke them below 0.3 (stride 0.2 → 50 words, 10 of 16 walks ending in a jump). A real step-size dial is possible — a step costing 1 + (step ÷ size)², ranked by the cheapest cost still to go — but it gets some spelling walks stuck (light → alight → daylight → dark), so MaxSteps carries the pace instead (2026-10-31).
- **How many neighbors a space offers a walk** at each step is the space's own, not a setting (it was one, CandidatesPerStep, until 2026-10-31): every space in a walking journey offers its nearest elements, the leading one or not, so the setting could sit nowhere without sitting where it does nothing. More let a walk find a ladder where fewer leave it to jump at the end; sound offers 48 (blind, 72 sound pairs whose journeys differ, 2026-10-31: 3.9 of 5 and 72% rated good at 48 against 3.7 and 56% at 24, better in 32 pairs and worse in 20; final jumps 42 → 28 of 584 journeys in one language, 26 → 13 of 834 across seven; same speed, since sound weighs about 800 readings to find its nearest either way). Spelling at 48 barely changed (80 → 76 final jumps of 589), so it keeps 24. Neither more Drift nor exploring more paths helped as much: a walk is never stuck — the goal is always a candidate — its final jump is the cheapest arrival it found.
- **Affinities** — what the space prefers among the candidates (§4).
- Defaults: meaning Gradient · MinGap 0.12 (near-duplicates collapse; translations and a word's other forms are distance 0) · MaxSteps 13 (up to 12 words between; more let rare words in); sound Walk · 0 · 13 (more get noisy) · 48 candidates a step; spelling and look Walk · 0 · 25 · 24; characters along an order Gradient · 0 · one step per character (a → z passes all 26 letters). No space has affinities until given some.
- Spelling and look always consider words up to two letters away: a walk prefers one-letter steps and changes two only where none leads on; three or more found the same walks at every pace, so there is no setting for it.

**Arrival:** besides the neighbors the spaces propose, the goal itself is a candidate from every word on the way, so a walk arrives as soon as stepping onto it is worth the step (sound used to wander until its steps ran out, because *dog* is rarely among *dag*'s proposed neighbors) — but never from the start: stepping from the start straight onto the goal never counts as arriving, so a journey passes through at least one word (*cat → pet → dog*, *king → monarch → queen*, not *cat → dog*). A step that does not move at all (homophones in sound: *rain → reign*) is never taken. Cheapest arrival wins; if none arrives, the closest attempt plus a final jump to the target.

## 4. Affinities — *where it goes* **[decided]**

- A preference that re-ranks candidates without proposing any. **Affinities are named after the quality they measure; their setting says where on it you want to be (`Value` for a quantity, `Languages` for languages); their weight is how hard they pull.** **Built: `Length`** (Value = the preferred length in letters) and **`Rarity` — the register dial** (Value 0 = everyday words … 1 = the rarest; rarity packs — one ranking per language, built from frequency lists, combined symmetrically — with log-scaled rank) and **`Language`** (Languages = the preferred languages; a word with a reading in one of them costs nothing). Every affinity judges a candidate together with its languages — the union over the language-aware spaces in the mix, as the navigator knows them (`Navigator.LanguagesOf`, the same union the result's `Languages` reports). Planned: prefer-letter.
- The "scenic tour through cousin languages" is just the **`Language`** affinity, not a mode.
- Affinities belong to a **space** (`SpaceOptions.Affinities`) — different spaces want different preferences (meaning everyday words, sound perhaps none) — and in a mix count as much as their space does. They **choose among the candidates for a step, never make a step itself dearer**: in both modes a candidate pays only what it costs beyond the best one on offer (a walk charged in full leapt instead of stepping: sound walks preferring everyday words at 0.3 fell from 4.5 words between to 1.5; choosing, they keep 3.3 and their rare words fall from 26% to 12%).

## 5. Behaviors — *how it moves* **[decided; built]**

The performance stage turns **one global progress into a per-element *local* progress**. This is exactly each element's `Progress` in the result (§10). Built as `IBehavior` (a stack on `TextLerp`, applied in order): **Stagger** (cascading overlap), **Wave** (a soft completion front sweeps across), **Typewriter** (strict left-to-right), **Shuffle** (seeded random order). Each is named after the familiar motion it imitates.

- **NOT ours — external:** anything that just reshapes the single progress scalar over the whole timeline — `pingpong`, `bounce`, `cyclic`, `ease`, `reverse`, `delay`. vvvv's LFO/envelope/transition nodes drive the progress pin; we never reimplement them.

> Test: *can it be produced by reshaping the single progress scalar before Lerp?* Yes → external (host drives progress). No → internal behavior.

This is why `Wave`/`Shuffle`/`Typewriter`/`Fade` are **not a separate "effects" family** — they're behaviors; and the old whole-timeline ones simply leave the library.

## 6. Deep mixing **[decided]**

- Navigate a **weighted mix of spaces** at once: the navigator's distance is the weighted average of each space's distance, so the spaces *vote together on each step* and produce one coherent path ("combine the judgment, not the finished output").
- The magic lives where spaces **agree** — cognates are exactly the words close in sound *and* spelling *and* meaning at once. A mix hugs that ridge.
- Requirement: every space must score **any** candidate, not just ones it proposed. (Cost note: deep-mixing Semantic needs embeddings over the whole vocabulary, not just a translation dictionary.)
- **Translations and other forms at distance 0.** Every language's words are points in one shared space — more languages are just more points, and a journey crosses them freely. A word and its translations are **one point**: the meaning packs carry, for each word, the point it shares with its translations — from the dictionary's translation tables, each word joining the English word it translates when the two already sit near each other (within 0.3; a translation of another sense, peace ~ Ruhe "quiet", keeps its own place) — and meaning measures them at distance 0 (perro, chien and dog). The same word in another form or language is one point too: close in meaning (within 0.35) while sharing most of its beginning (at least 3 letters and 55% of the longer word, accents and case aside) — triste and tristeza, silence and silent, plant and planta. The measured embedding alone cannot tell these apart from good steps (frei ~ befreien 0.19 and plant ~ plante 0.11 against weisheit ~ klugheit 0.08); on journeys people judged, repeats were most of the noise, and this pair of rules catches about half of them while rarely removing a word judged a good step (prisoner after prison). No two words of a journey may sit closer than a space's MinGap, whatever their languages — not only neighbors but any two, and none close to the start or the goal (no pacifist … pacifista, no caballo right before horse), so a journey never swings back to where it was.
- Each space comes with its **weight** (and its own pace and limits) in one `SpaceOptions`. Weights may be animated over progress — like faders on a mixer (start by sound, end by meaning).

## 7. Granularity & pairing **[decided; built except merge/split & reflow]**

- Text is a unit hierarchy: `document → blocks (paragraphs) → lines → words → characters`. **Granularity = which level the space's elements live at** — and only words/characters are navigable (no space lays out paragraphs); the levels above are **structural** and belong to pairing. **Built:** TextLerp parses both texts into blocks (separated by blank lines) → lines, pairs each level with the same machinery (substitution cost = normalized edit distance between the units' texts), and a count mismatch at any level appears/disappears a whole unit *of that level* — an extra line types in as a line, an extra block as a block, and its separators come and go with it. Works identically at word and character granularity. Line endings are normalized (CRLF/CR → LF); rendering settles to single spaces / `\n` / `\n\n`.
- One shared **pairing** component (`IPairing`) pairs source units with target units → **pairs**. A pair = `(source-or-∅, target-or-∅, indices)`. A pair is a journey with possibly-empty endpoints, so **travel / appear / disappear are one shape** (appear = empty source, disappear = empty target; a pair with an empty end uses a simple entrance/exit behavior); its **State** says which: Travels, Appears or Disappears.
- **Punctuation [decided]: decoration, not a unit.** No space can lay out a comma, so punctuation never journeys — it rides its word. **A token is an element plus its decoration:** `"cat,"` = the element `cat` (which journeys and pairs — `cat,` pairs with `cat`) plus decoration that switches from the source's to the target's at the element's halfway point. Word-internal marks (apostrophes, hyphens, combining marks) stay in the element; an all-decoration token (em-dash, emoji) is its own element.
- **Pairings [decided 2026-10-14]:** all keep order (a Needleman–Wunsch alignment) and receive the lerp's navigator. **`Ordered`** (default): each word pairs with the word in its place, except where words both texts share line up and stay still (*the cat sat → cat sat down* keeps *cat sat*; one shared word alone shifts nothing) — so texts with nothing in common never make words disappear and reappear. **`Positional`**: always word for word; only a count difference appears/disappears, where shared words line up. **`Closest`**: words line up with the closest word by the navigator's distance, letting others appear/disappear (by spelling, *cold dark night → warm bright day* pairs *dark→warm*, *night→bright*). `Free` (reorder) is not built.
- **Newlines:** structural by default; content-flow (reflow) opt-in.

**[open]** many-to-one / one-to-many merge-split (`I'm→I am`); the reflow (content-flow) mode; exact whitespace preservation (indentation survives only at character granularity).

## 8. Goals, routes, wanderer **[routes built; wanderer deferred]**

- **The goal is a scorer** (the keystone seam): `Fixed` aims at a target word; `Open` has no pull. The navigator never assumes the target is a word — it just asks for "remaining" cost.
- **Route** — an ordered list of anchor words the path must hit. A→B is two anchors; waypoints are extra anchors. (A route parameter, not a space.) **Built end-to-end:** `Route.Via` at the navigator, and a `waypoints` parameter on `TextLerp` — every *traveling* pair detours through the waypoints in order; identical pairs and appearing/disappearing units stay put.
- **The wanderer [deferred]** — its own thing, not a lerp: a navigator roaming with no destination, with its own configuration (the name echoes vvvv's own `Wanderer` nodes). Built on the `Open` goal. **Extrapolation past 1** = the wanderer kicking in past the endpoint; **progress** then means distance traveled, not start→end. How determined or open a journey *with* a target is, is its travel mode's Drift (§3).
- Build A→B first; keep the goal-as-scorer seam so condition-targets / the wanderer come cheap.

## 9. Resolution / step count **[decided model; tuning open]**

Three distinct knobs: **path length** (MaxSteps; also requestable via densify/subsample — `≈ smoothness`), **frame sampling** (free; can't exceed path length), **sub-step lerping** (run an inner character space between consecutive path words for smoothness beyond the word count).

## 10. Result model **[decided]**

- A result (`TextResult`) is the **`Text`** as shown, the overall **`Progress`**, and **one list of `Elements`** — the things that journey: words when the spaces work on words, characters when they work on characters (a block or line appearing or disappearing whole is one element). Never two levels: at character level each element simply is a character.
- Each **`Element`**: its **`Text`** as shown now (with punctuation); **`From`** and **`To`**, the source and target elements it journeys between (empty when it appears / disappears); **`Origin`** — **Source**, **Target** or **Tween** (a word passed on the way, like the in-between drawings of an animation); its own **`Progress`** (*behaviors, §5, give each element its own*); **`SourcePosition`** / **`TargetPosition`**, its place in each text counted in elements from 0 across the whole text (-1 when absent) — so a renderer can slide a word from its old place to its new one; its **`Languages`** (when a language-aware space is in the mix — the union over all of them — else empty); and **`Start`** / **`Length`**, where it sits in `Text`.
- Spaces and line breaks between elements are gaps, not elements. A shader wanting one instance per character expands each element by its Start and Length.
- **[future]** an *agreement* signal per element (how strongly the mixed spaces concurred + dominant space — the cognate-ridge signal). Designed, not yet computed by anything, so it does not exist in code.

## 11. Lexicon pipeline **[decided; partly built]**

```
formats (Numberbatch, ipa-dict, WikiPron, frequency lists, lemma lists, …)
  → readers (one per format, named after it: SemanticSources, PhoneticSources)
  → curated per-language packs (PackBuilder): semantic packs, phonetic packs
  → per-space indexes (precomputed neighbor lookup)
  → navigation
```

Each space/affinity reads only the data it needs (Phonetic→pronunciations, Semantic→embeddings, Length→letters, Rarity→frequency lists). A space is unavailable for a word lacking its data.

**Semantic data — built.** Source: **ConceptNet Numberbatch** cross-lingual word embeddings — all languages share *one* vector space, so cross-lingual cosine works directly. **License: CC BY-SA 4.0** (attribute Luminoso Technologies; share-alike binds the **data derivative** — a subset/index/pack counts — not the code, so the code stays MIT). Fallbacks surveyed: fastText aligned vectors (CC BY-SA 3.0), Wiktionary/kaikki or PanLex (CC0) translation pairs, OMW (Apache-2.0).

**The pipeline as built (the `tools/PackBuilder` CLI; see docs/DATA.md):** per-language vocabulary curation (frequency top-N ∩ lemma filter — inflected forms of another word never enter the data; a form that is also a lemma survives; plus a per-language blocklist) → **semantic packs**: one pass over Numberbatch, every (spelling, language) reading kept, an IVF nearest-neighbor index, one binary **`.sempack`** per language; **phonetic packs**: each language's pronunciation source (ipa-dict or WikiPron) under the same curation, one reading per word, one text pack per language; **rarity packs**: each language's whole frequency list as a ranking (cleaned, not cut), for the Rarity affinity. Runtime = `Semantic.Load(packs)` / `Phonetic.Load(packs)` — languages combine **symmetrically** (load order never matters; a shared spelling keeps every reading). **The packs define the traversable vocabulary**: one language gives monolingual journeys; several let journeys roam across languages. Word *quality* is a data decision — the engine never stems or filters vocabulary.

## 12. Packaging **[decided; built]**

**One assembly: `VL.TextInterpolation`** (project `src/VL.TextInterpolation/`, MIT) — the model, all spaces (Ordinal, Orthographic, Visual, Phonetic, Semantic), navigator, behaviors, pairing, result. The earlier Core/Phonetic/Semantic *assembly* split was abandoned: vvvv loads each referenced C# project in its own context, so a separate add-on assembly dragged in its own copy of Core → two distinct `ISpace` types → cross-package spaces couldn't connect to a Navigator. One assembly = one `ISpace`.

**Data stays separate and optional** (gitignored `src/Data/`, per-dataset licenses — see docs/DATA.md): phonetic packs for Phonetic, semantic packs (Numberbatch-derived, CC BY-SA) for Semantic, frequency and lemma lists for curation. The modularity moved from *assemblies* to *data*: a space without its data is simply inert.

## 13. Performance **[decided principle]**

Real-time lerping between two multi-paragraph poems at 60fps+ is achievable because **planning is one-time and performing is per-frame.**

- **The plan is an immutable artifact keyed by `(from, to, navigator-config)`** — tokenize, pair, and find every pair's route once, when the text or the space mix changes. This is the only expensive work (graph search / neighbor queries); it is cacheable and runs in the background: `Load (Async)` and `TextLerp (Async)` (process nodes) redo their work when an input changes, keep the last result until the new one is ready, drop a plan whose inputs changed before it finished, and show the source text standing still until the first plan is ready.
- **Per-frame work only samples the plan** — distribute global progress into per-element local progress (behaviors), index each precomputed path, stitch the string + characters. O(characters) arithmetic, sub-millisecond for hundreds of characters. So **scrubbing progress 0→1 is free.**
- **Animating progress is free; animating the weights, the words, or the options re-plans** (different inputs → different paths) — throttle or recompute-on-release for live weight moves.
- **Sampling is distance-paced:** each path word holds the screen in proportion to how far its step actually travels (arrival times from the mixed distance), so dense clusters don't rush and big leaps don't linger.
- **Measured (2026-07):** `.sempack` load ≈ 1–2 s for 100k words (vs ~90 s raw-text preprocess — hence packs). Gradient plans in low ms per leg (one full projection scan of 100k × 300-dim). Phonetic: the curated per-language packs (PackBuilder, 2026-10) load in ≈ 0.25 s for English, ≈ 0.7 s for all seven languages (≈ 120 MB with their coordinates) — the raw 1.88M-word dictionaries (≈ 9 s) are no longer loaded at runtime. Walks (2026-10-31, one journey at a time over the 844 evaluation pairs, beam 8): sound ≈ 45 ms a journey in one language, ≈ 120 ms across all seven; spelling ≈ 9 ms. What made them fast, without changing a single journey: spelling and look find a word's neighbors by the pairs of letters it shares (two words two edits apart share all but four of the longer one's), not by trying every word of about its length (123 → 9 ms); sound finds the readings nearest in coordinates along their 32 main axes first, where most readings are already too far to need their full distance (258 → 120 ms across all seven); and a walk works out once per leg what each candidate is to the goal, and asks only spaces with a MinStep whether two words are one point.
- **Planning runs the routes in parallel (2026-10-14)**, a route that repeats in the text found once: two real ~130-word paragraphs plan in ≈ 2.5–3 s by spelling or meaning walk and ≈ 1 s by meaning gradient (20 cores; 7–8 s and 2.5 s one at a time). The slowest routes now set the time.
- **GPU**: the lerp logic stays on CPU (graph search is a poor GPU fit, and it's one-time anyway). The GPU's job is rendering — and the per-element result (progress, origin, positions, languages) is exactly the per-instance data a shader consumes (fade / scale / slide / color / glow-on-cognate). CPU emits the table; the shader makes it move.

## 14. Naming **[locked]**

**Principles — never departed from:** **one vocabulary** in every layer (public API, internal code, namespaces, files and folders, data, PackBuilder flags, tests, docs — no separate "surface" and "internal" names), and **readability** for patchers *and* developers alike: a name should explain itself; the precise technical term goes in the description. Names of external standards and datasets keep their own names and appear only where we handle them (IPA, ASCII, Unicode, Numberbatch, ipa-dict, WikiPron). American spelling. Plain words that aren't names (synonyms, British spellings) live as node-browser **tags**.

**The core nouns:** **Element · Space · Navigator · Affinity · Behavior**, plus **TextLerp** (the public entry point — the lerp is the founding analogy and is not to be renamed). "Space" = the layout (its original color-space meaning). "Sense" is an *analogy* only (§1), never the name of a thing.

**Families are categories** (namespaces = vvvv node-browser categories): `Spaces`, `Affinities`, `Behaviors`, `Goals`, `Pairings`, `Navigation`, `Results`. Members are named bare — the category carries the family — and interfaces keep the family noun (`ISpace`, `IAffinity`, `IBehavior`, `IGoal`, `IPairing`). Each family has one naming rule:

| Family | Rule | Members |
|---|---|---|
| Spaces | the adjective completing "___ distance" | `Ordinal` (created by `Alphabet`, `Ascii`, `Unicode`, `Sequence`), `Orthographic`, `Visual`, `Phonetic`, `Semantic` |
| Affinities | the quality measured; its setting says where on it (`Value`, or `Languages`) | `Length`, `Rarity`, `Language` |
| Behaviors | the familiar motion imitated | `Stagger`, `Wave`, `Typewriter`, `Shuffle` |
| Goals | the adjective completing "a ___ goal" | `Fixed`, `Open` |
| Pairings | the adjective completing "___ pairing" | `Ordered`, `Positional`, `Closest` (later `Free`) |

**Vocabulary:** an **element** is what travels; a **token** is an element plus its **decoration** (punctuation). A **pair** is what the pairing makes: a source unit and the target unit it journeys to, either of which may be absent. A **reading** is a word's (spelling, language) variant — a spelling shared by several languages has several readings. Spaces with positions have **coordinates** (never "chart"). Each space in a mix has its own **options** (`SpaceOptions`: Weight, Mode, MinGap, MaxSteps, Affinities); a space's or affinity's strength in a mix is its **weight**. Travel modes are **Walk** (PathsExplored, Drift) and **Gradient** (Drift), each carrying only the settings it uses; **Drift** is how far a journey may stray from its most direct course, in each mode the way that mode travels. A result is made of **elements**, each with an **origin** (Source, Target, Tween); an element's place in the source or target text is its **position**. The built per-language data are **packs** (semantic packs, phonetic packs); the downloads they are built from are **sources**. The whole-timeline progress shapers (bounce/pingpong/ease…) are *not* library types — they drive the progress pin from vvvv.

## 15. Open / next

- **[open]** pairing merge/split (`I'm→I am`), reflow default, punctuation rule (§7); scoring default tuning (§3).
- **[open]** computing the agreement signal (§10) — the cognate-ridge detector.
- **[open]** gradient refinements: an absolute off-line cap (a hard "corridor" for antipodal pairs), arc (slerp) instead of chord sampling.
- **[open]** the phonetic distance's costs know articulation, not the ear: s and θ are neighbors by place yet easy to tell apart, f and θ are not; perceptual confusion data could set the costs (the coordinates follow whatever the costs say).
- **[open]** a shared affinity-penalty scale across travel modes — affinities now only choose among a step's candidates in both modes (2026-10-31), but Walk weighs that choice against (d ÷ scale)² step costs and Gradient against raw d, so one weight still bites differently per mode (§3, §4).
- **[open]** the Walk beam's ranking mixes two scales: Σ (d ÷ scale)² step costs + the raw remaining distance, so cheap sideways steps can crowd goal-ward paths out of the beam. Tried 2026-10-14: measuring the remaining distance in each space's scale too shortened some walks (sound: rain → sane → snow, was 26 steps) and sent others wandering (sound: sun → moon 16 steps, was 3) — not adopted; needs a proper study (§3).
- **[open]** data/perf runway: HNSW upgrade for Propose recall/speed, sub-step character lerping between path words (§9).
