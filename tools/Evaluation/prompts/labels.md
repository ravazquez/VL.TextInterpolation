You are an independent judge labeling the intermediate words of "meaning journeys" made by a text tool. Read ONLY this file:
<batch file>
Do not open any other file in that folder or its parent.

A journey turns a start word A into an end word B through intermediate words: `A → w1 → w2 → … → B`. The goal is artistic: every intermediate word should be a real, recognizable word that belongs on the way from A's meaning to B's meaning, so the sequence reads like a thesaurus walk (ideal: `hot → warm → lukewarm → cool → cold`; `seed → sprout → seedling → sapling → tree`). Each line says whether one language or all seven (en, es, de, fr, it, ru, pt) were available; with all seven, switching languages is fine in itself.

Label EVERY intermediate word (not A, not B) with exactly one letter:
G — good stepping stone: clearly belongs on the way from A to B, in a sensible place.
W — weak: loosely related, tolerable but not convincing.
X — belongs on the way, but out of order (would fit earlier or later).
R — repeat: a translation, inflected or derived form, or near-identical word of something already shown earlier (A included) or of B — adds nothing new (e.g. `pacifist → pacifista`, `frei → befreien → befreit`, `plant → plante`).
S — wrong sense: follows another meaning of A, B or a neighbor (e.g. caterpillar → bulldozer, via caterpillar tracks; `sweet → cute`).
U — unrelated to this journey.
O — obscure or very rare word, a name, or a word not from an available language.
Judge meaning only, never spelling resemblance.

Write your labels to:
<labels file>
one line per journey: `id<TAB>letters separated by single spaces`, one letter per intermediate word in order — the count must equal the number of words between A and B. Example for `hot → warm → toast → hottie → cool → cold`: `1.7	G W S G`. Label every journey. Reply with only the number of journeys labeled.
