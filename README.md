# VL.TextInterpolation

A text interpolation library for **vvvv gamma** — lerp between strings using customizable "text spaces".

## 🎯 Concept

Just like you can lerp between colors using different color spaces (RGB, HSL, LAB), this library lets you lerp between text strings using different **text spaces**:

- **AsciiSpace**: Cycles through ASCII characters (typewriter effect)
- **ShuffleSpace**: Scrambles characters before settling (slot machine effect)
- **AlphabeticSpace**: Transitions through the alphabet
- **DirectSpace**: Simple snap from source to target

## 📦 Installation

```
nuget install VL.TextInterpolation
```

## 🚀 Quick Start

### In C#

```csharp
using VL.TextInterpolation;

// Simple lerp with default space
var result = TextLerp.Lerp("hello", "world", 0.5f);
Console.WriteLine(result.Text);  // Something like "wgrld"

// Use a specific space
var space = TextSpaces.Shuffle;
result = TextLerp.Lerp("hello", "world", 0.5f, space);

// Configure the space
var customSpace = new ShuffleSpace(
    Seed: 42,
    SettleOrder: SettleOrder.Sequential,
    SettleSpread: 0.8f
);
result = TextLerp.Lerp("hello", "world", 0.5f, customSpace);
```

### In vvvv gamma

1. Reference the NuGet package
2. Find nodes in the `Text.Interpolation` category
3. Connect a `ShuffleSpace` (or other space) to the `Lerp` node

## 🏗️ Architecture

### Core Types

| Type                  | Description                                                   |
| --------------------- | ------------------------------------------------------------- |
| `ITextSpace`          | Interface for interpolation strategies                        |
| `InterpolationResult` | Immutable result with text and per-character metadata         |
| `CharacterInfo`       | State of each character (Source, Target, Transitioning, etc.) |
| `TextSpaceBase`       | Base record for implementing custom spaces                    |

### Built-in Spaces

| Space             | Effect                                            |
| ----------------- | ------------------------------------------------- |
| `AsciiSpace`      | Cycles through ASCII range                        |
| `ShuffleSpace`    | Random scramble with configurable settle patterns |
| `AlphabeticSpace` | A→Z transitions                                   |
| `DirectSpace`     | Hard cut at threshold                             |

### Progressive Disclosure

**Level 0 - Just works:**

```
Lerp("hello", "world", 0.5f)  // Uses default Shuffle space
```

**Level 1 - Choose a space:**

```
Lerp("hello", "world", 0.5f, TextSpaces.Ascii)
```

**Level 2 - Configure the space:**

```
Lerp("hello", "world", 0.5f, new ShuffleSpace(Seed: 42))
```

**Level 3 - Create your own space:**

```csharp
public sealed record MySpace : TextSpaceBase
{
    public override string DisplayName => "My Space";
    public override string Description => "Does something cool";

    protected override InterpolationResult InterpolateCore(...)
    {
        // Your logic here
    }
}
```

## 🔮 Roadmap

- [ ] Word-level interpolation
- [ ] WordLadderSpace (dictionary-based transitions)
- [ ] MultilingualSpace (Romance language cognates)
- [ ] Easing combinators
- [ ] Spread-optimized batch operations

## 📜 License

MIT
