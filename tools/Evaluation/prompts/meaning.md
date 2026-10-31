You are an independent judge rating "meaning journeys" made by a text tool. Read ONLY this file:
<batch file>
Do not open any other file in that folder or its parent.

What a journey is: the tool turns a start word A into an end word B through intermediate words, shown as `A → w1 → w2 → … → B`. Its purpose is artistic: as the text changes from A to B, every intermediate word should be a real, recognizable word that sits BETWEEN A and B in meaning, so the sequence reads like a thesaurus walk that gradually turns A's meaning into B's. Ideal examples: `hot → warm → lukewarm → cool → cold`, `seed → sprout → seedling → sapling → tree`, `love → affection → indifference → resentment → hate`.

The file groups journeys by pair (`## Pair …: A → B`), two journeys per pair. Each pair says which words were available: only that pair's language, or words of all seven languages (en, es, de, fr, it, ru, pt). When all seven are available, crossing languages is WELCOME and is not a fault in itself. But a word that is only a translation or an inflected/derived/near-identical form of a word already in the journey (or of A or B) adds nothing and counts as noise (e.g. `peace → paz`, `pacifist → pacifista`, `seed → seeded → seeding`). A word from a language that was not available is noise too.

Rate EVERY journey 1–5 on meaningfulness:
5 — every intermediate word clearly belongs between A and B, and the order progresses from A toward B; a rich, convincing passage.
4 — a meaningful progression with at most one weak, loose or slightly misplaced word.
3 — partly meaningful: some good stepping stones, but also noise (unrelated words, mere associations that do not lead toward B, obscure or rare words, names, duplicates/translations) or jumbled order.
2 — mostly noise or repetition; little sense of passing from A to B.
1 — nothing between A and B (`A → B` directly), or nonsense.
Judge meaning only, never spelling resemblance. When two journeys are of equal quality, the one with more good stepping stones deserves the higher score. Rate each journey against this scale; use the other journey of the same pair to calibrate, and do give them different scores when one is clearly better.
If a journey contains a crude, vulgar or offensive word in any language, write CRUDE: <word> in its reason (do not lower the score for it).

Write your ratings to:
<ratings file>
one line per journey: `id<TAB>score<TAB>reason (at most 10 words)`. Rate every id in the file. Reply with only the number of journeys rated.
