# Changelog

Versions follow semantic versioning:

- **patch** (1.0.1): fixes only;
- **minor** (1.1.0): new nodes or pins, existing patches keep working;
- **major** (2.0.0): changes that break existing patches.

A pre-release has a suffix (`-alpha`). Each release has a `## x.y.z` section here;
the release workflow publishes it as the release notes and refuses to release
without it.

## 0.1.0-alpha

First pre-release, for vvvv gamma 8 and newer.

- `TextLerp` and `TextLerp (Async)`: lerp one text into another through a mix of
  spaces, element by element.
- Spaces: `Semantic` (meaning), `Phonetic` (sound), `Orthographic` (spelling),
  `Visual` (look) and `Ordinal` (characters, along an order that can wrap like
  a split-flap drum), for English, Spanish, German, French, Italian, Russian
  and Portuguese.
- `Navigator`, with `Walk` and `Gradient` journeys, preferences per space
  (`Length`, `Language`, `Rarity`), and `Avoid` for profanity.
- Behaviors: `Stagger`, `Wave`, `Typewriter`, `Shuffle` and `Steady`.
- `PackBuilder`: downloads the sources from their publishers and builds the
  packs on your machine. `PackFolders` says where they are. Every `Load` takes
  pack files or a folder of them.
