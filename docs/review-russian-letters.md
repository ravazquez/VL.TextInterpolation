# Review: Russian letter data

*For a Russian speaker checking the library's Russian letter data — no code needed. Please
answer next to each question; anything marked wrong or missing will be fixed.*

The library animates text through "spaces": ways of laying out letters or words so that it can
step from one to the next. Three of them use hand-made data about Russian letters. Each section
says where that data lives in the code, for whoever applies the answers.

---

## A. The alphabet order

Used when a word animates letter by letter through the alphabet (к → л → м …).

а б в г д е ё ж з и й к л м н о п р с т у ф х ц ч ш щ ъ ы ь э ю я

- Is this order right?

*Code: `src/VL.TextInterpolation/Spaces/Ordinal/Alphabets.cs`, the `"ru"` line.*

---

## B. Which letters look alike

Used by the "Visual" space, which steps through words that *look* similar. Each pair has a
number: **0 = look identical, 1 = unrelated shapes.** Pairs not listed count as 1.

**Same shape as a Latin letter → 0.05**
а/a · е/e · о/o · р/p · с/c · у/y · х/x · к/k

**Same letter with a different mark → 0.15**
ё/е · й/и

**Look-alike shapes**

| Pair | Value | Pair | Value | Pair | Value |
|---|---|---|---|---|---|
| ш/щ | 0.20 | ц/щ | 0.35 | п/л | 0.40 |
| б/6 | 0.20 | ц/u | 0.35 | и/u | 0.40 |
| з/3 | 0.20 | ш/w | 0.35 | н/h | 0.40 |
| ь/ъ | 0.25 | и/н | 0.35 | т/t | 0.40 |
| п/n | 0.25 | п/н | 0.35 | в/b | 0.40 |
| г/r | 0.30 | м/m | 0.35 | б/в | 0.40 |
|  |  | ь/ы | 0.35 | ъ/ы | 0.40 |
|  |  | ь/b | 0.35 | з/э | 0.40 |
|  |  | ч/4 | 0.35 | э/е | 0.40 |
|  |  |  |  | ж/х | 0.40 |
|  |  |  |  | я/r | 0.45 |
|  |  |  |  | л/n | 0.45 |

Because Cyrillic о, с, е… share their Latin twins' shapes, they also share the Latin
look-alikes: о/с 0.30, о/е 0.30, с/е 0.25, а/о 0.40, а/е 0.40.

- Are these values sensible?
- Which look-alike pairs are missing?
- These are **print** shapes. Should italic or handwritten shapes count too (italic т looks like
  m, д like g)?

*Code: `src/VL.TextInterpolation/Spaces/Visual/VisualDistance.cs` — the twins in `LatinTwin`,
the pairs in the block "Cyrillic shapes without a Latin twin".*

---

## C. Rough pronunciation for unknown words

Used by the "Phonetic" space (closeness by sound) only for Russian words that are **not** in its
pronunciation data (about 13,000 words come from Wiktionary). Such a word is pronounced one
letter at a time:

| Letter | Sound | Letter | Sound | Letter | Sound |
|---|---|---|---|---|---|
| а | a | к | k | х | x |
| б | b | л | l | ц | ts |
| в | v | м | m | ч | tɕ |
| г | ɡ | н | n | ш | ʂ |
| д | d | о | o | щ | ɕː |
| ж | ʐ | п | p | ъ | silent |
| з | z | р | r | ы | ɨ |
| и | i | с | s | ь | softens the consonant before it |
| й | j | т | t | э | e |
|  |  | у | u |  |  |
|  |  | ф | f |  |  |

- е ё ю я: "je jo ju ja" at the start of a word or after a vowel, ъ or ь; otherwise they soften
  the consonant before them ("ʲe ʲo ʲu ʲa").
- Deliberately ignored: unstressed о sounding like a (vowel reduction), final devoicing
  (хлеб → хлеп), consonant assimilation.

- Is this acceptable as a rough fallback for words outside the data?
- Is anything clearly wrong?

*Code: `src/VL.TextInterpolation/Spaces/Phonetic/FallbackTranscription.cs`, the method
`AppendCyrillic`.*
