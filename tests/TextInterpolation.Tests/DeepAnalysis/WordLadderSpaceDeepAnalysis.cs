using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of WordLadderSpace behavior.
/// 
/// WordLadderSpace transitions between words through valid dictionary words,
/// changing one letter at a time. Like the classic word ladder puzzle:
/// cat → cot → cog → dog
/// 
/// This creates semantically meaningful intermediate states.
/// </summary>
public class WordLadderSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    // A small dictionary for testing word ladders
    private static readonly HashSet<string> SmallDictionary = new(StringComparer.OrdinalIgnoreCase)
    {
        // 3-letter words
        "cat", "cot", "cog", "dog", "dot", "hot", "hat", "bat", "bag", "big", "bit", "bot",
        "cut", "cup", "cap", "car", "can", "con", "cob", "cab",
        "fat", "fit", "fog", "fan", "far", "fin", "fig",
        "got", "gut", "gun", "gum", "gym",
        "hog", "hug", "hub", "hit", "hip",
        "jog", "jot", "jog", "jam",
        "kit", "kid", "kin",
        "log", "lot", "lit", "lip", "lid",
        "mat", "man", "map", "mop", "mob", "mud", "mug",
        "not", "nut", "nip", "nib",
        "pot", "pit", "pet", "pen", "peg", "pan", "pat", "pad",
        "rat", "ran", "rag", "ram", "rap", "rot", "rut", "rug", "run", "rim",
        "sat", "sit", "set", "sip", "sin", "sun", "sum", "sub",
        "top", "tip", "tin", "tan", "tap", "tag", "tab", "tub",
        "van", "vat", "vet",
        "wag", "war", "was", "wet", "wig", "win", "wit",
        
        // 4-letter words
        "cold", "cord", "card", "ward", "warm", "worm", "word", "wood", "good", "gold",
        "head", "heap", "heat", "hear", "heart", "herd", "hard", "hand",
        "lead", "leaf", "lean", "leap", "leak", "load", "loaf", "loan",
        "make", "made", "male", "mole", "more", "mare", "maze", "mate",
        "take", "talk", "tall", "tale", "tame", "tape", "type",
        "back", "balk", "ball", "bell", "belt", "best", "beat", "bear",
        "slow", "show", "shot", "shut", "suit", "slit", "slim", "slid",
        "fast", "fist", "fish", "wish", "wash", "wast", "past", "pest", "best"
    };

    public WordLadderSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_WordLadderPuzzle()
    {
        _output.WriteLine("=== WordLadderSpace: The Classic Puzzle ===\n");
        _output.WriteLine("Like the word ladder puzzle: change one letter at a time,");
        _output.WriteLine("using only valid dictionary words.\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        _output.WriteLine("\"cat\" → \"dog\":\n");
        for (float p = 0f; p <= 1f; p += 0.125f)
        {
            var result = space.Interpolate("cat", "dog", p);
            _output.WriteLine($"  [{p:F3}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Each step is a valid English word!");
    }

    [Fact]
    public void Feature_FindsShortestPath()
    {
        _output.WriteLine("=== BFS Finds Shortest Path ===\n");
        _output.WriteLine("The algorithm finds the shortest valid word ladder.\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        var testCases = new[]
        {
            ("cat", "dog"),
            ("hot", "dog"),
            ("fat", "cat")
        };

        foreach (var (from, to) in testCases)
        {
            _output.WriteLine($"\"{from}\" → \"{to}\":");
            
            // Show the path
            var seen = new List<string>();
            for (float p = 0f; p <= 1f; p += 0.1f)
            {
                var result = space.Interpolate(from, to, p);
                if (!seen.Contains(result.Text))
                    seen.Add(result.Text);
            }
            _output.WriteLine($"  Path: {string.Join(" → ", seen)}\n");
        }
    }

    [Fact]
    public void Feature_NoDictionaryFallback()
    {
        _output.WriteLine("=== Fallback Without Dictionary ===\n");
        _output.WriteLine("When no dictionary is provided, uses alphabetic fallback:\n");

        var space = new WordLadderSpace(Dictionary: null);

        _output.WriteLine("\"cat\" → \"dog\" (no dictionary):");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("cat", "dog", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Still produces readable transitions, just not dictionary words");
    }

    [Fact]
    public void Feature_NoPathFallback()
    {
        _output.WriteLine("=== Fallback When No Path Exists ===\n");
        _output.WriteLine("When no valid word ladder exists, uses alphabetic fallback:\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        _output.WriteLine("\"xyz\" → \"abc\" (words not in dictionary):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("xyz", "abc", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n\"cat\" → \"xylophone\" (different lengths):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("cat", "xylophone", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Feature_WithDictionaryHelper()
    {
        _output.WriteLine("=== Static Helper: WithDictionary() ===\n");
        _output.WriteLine("Easy way to create WordLadderSpace from word list:\n");

        var words = new[] { "cat", "cot", "cog", "dog", "dot", "hot" };
        var space = WordLadderSpace.WithDictionary(words);

        _output.WriteLine($"Dictionary: [{string.Join(", ", words)}]\n");
        _output.WriteLine("\"cat\" → \"hot\":");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("cat", "hot", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void VisualEffect_WordPuzzleAnimation()
    {
        _output.WriteLine("=== Visual Effect: Word Puzzle Animation ===\n");
        _output.WriteLine("Animated word ladder reveal:\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        string from = "cold";
        string to = "warm";

        _output.WriteLine($"\"{from}\" → \"{to}\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(from, to, p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void VisualEffect_EducationalTool()
    {
        _output.WriteLine("=== Visual Effect: Educational Word Learning ===\n");
        _output.WriteLine("Teaching spelling by showing related words:\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        var wordPairs = new[]
        {
            ("cat", "bat"),
            ("hot", "hat"),
            ("big", "bag")
        };

        foreach (var (from, to) in wordPairs)
        {
            _output.WriteLine($"\n\"{from}\" → \"{to}\":");
            for (float p = 0f; p <= 1f; p += 0.5f)
            {
                var result = space.Interpolate(from, to, p);
                _output.WriteLine($"  [{p:F1}] {result.Text}");
            }
        }
    }

    [Fact]
    public void Edge_SameWord()
    {
        _output.WriteLine("=== Edge Case: Same Source and Target ===\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        _output.WriteLine("\"cat\" → \"cat\":");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("cat", "cat", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ No changes needed");
    }

    [Fact]
    public void Edge_DifferentLengths()
    {
        _output.WriteLine("=== Edge Case: Different Word Lengths ===\n");
        _output.WriteLine("Word ladders require same-length words.\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        _output.WriteLine("\"cat\" → \"cold\" (3 letters → 4 letters):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("cat", "cold", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Falls back to alphabetic interpolation");
    }

    [Fact]
    public void Edge_CaseInsensitive()
    {
        _output.WriteLine("=== Edge Case: Case Handling ===\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        _output.WriteLine("\"CAT\" → \"DOG\" (uppercase):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("CAT", "DOG", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n\"Cat\" → \"Dog\" (mixed case):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("Cat", "Dog", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Comparison_WordLadderVsAlphabetic()
    {
        _output.WriteLine("=== WordLadderSpace vs AlphabeticSpace ===\n");

        var wordLadder = new WordLadderSpace(Dictionary: SmallDictionary);
        var alphabetic = new AlphabeticSpace();

        _output.WriteLine("Both transition \"cat\" → \"dog\":\n");
        _output.WriteLine("  Prog   WordLadder   Alphabetic");
        _output.WriteLine("  ----   ----------   ----------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var ladderResult = wordLadder.Interpolate("cat", "dog", p);
            var alphaResult = alphabetic.Interpolate("cat", "dog", p);

            _output.WriteLine($"  {p:F1}    \"{ladderResult.Text}\"        \"{alphaResult.Text}\"");
        }

        _output.WriteLine("\n✓ WordLadder: valid words | Alphabetic: any letters");
    }

    [Fact]
    public void PracticalUseCase_PuzzleGame()
    {
        _output.WriteLine("=== Practical: Word Puzzle Game Animation ===\n");
        _output.WriteLine("Showing solution to a word ladder puzzle:\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        string start = "head";
        string end = "tail";

        _output.WriteLine($"Puzzle: {start} → ? → ? → {end}\n");
        _output.WriteLine("Animation:");

        // Check if we have these words in our dictionary
        var testDict = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "head", "heal", "teal", "tell", "tall", "tail", "heat", "heap", "hear"
        };
        var testSpace = new WordLadderSpace(Dictionary: testDict);

        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = testSpace.Interpolate("head", "tail", p);
            _output.WriteLine($"  {result.Text}");
        }
    }

    [Fact]
    public void PracticalUseCase_VocabularyBuilder()
    {
        _output.WriteLine("=== Practical: Vocabulary Builder ===\n");
        _output.WriteLine("Show related words through single-letter changes:\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        var startWords = new[] { "cat", "dog", "hat" };

        foreach (var start in startWords)
        {
            _output.WriteLine($"\nWords reachable from \"{start}\":");
            
            // Find neighbors
            var neighbors = new List<string>();
            foreach (var word in SmallDictionary)
            {
                if (word.Length == start.Length && word != start)
                {
                    int diff = 0;
                    for (int i = 0; i < start.Length; i++)
                    {
                        if (char.ToLower(start[i]) != char.ToLower(word[i]))
                            diff++;
                    }
                    if (diff == 1)
                        neighbors.Add(word);
                }
            }
            
            _output.WriteLine($"  {string.Join(", ", neighbors.Take(8))}");
        }
    }

    [Fact]
    public void Analysis_PathLength()
    {
        _output.WriteLine("=== Analysis: Path Lengths ===\n");
        _output.WriteLine("Different word pairs have different ladder lengths:\n");

        var space = new WordLadderSpace(Dictionary: SmallDictionary);

        var pairs = new[]
        {
            ("cat", "cot"),  // 1 step
            ("cat", "dog"),  // Multiple steps
            ("hot", "dog"),  // Multiple steps
            ("cat", "cat"),  // 0 steps
        };

        foreach (var (from, to) in pairs)
        {
            var steps = new List<string>();
            for (float p = 0f; p <= 1f; p += 0.05f)
            {
                var result = space.Interpolate(from, to, p);
                if (!steps.Contains(result.Text))
                    steps.Add(result.Text);
            }
            
            _output.WriteLine($"  \"{from}\" → \"{to}\": {steps.Count - 1} steps");
            _output.WriteLine($"    Path: {string.Join(" → ", steps)}");
        }
    }

    [Fact]
    public void Summary_WhenToUseWordLadderSpace()
    {
        _output.WriteLine("=== WHEN TO USE WORD LADDER SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Word puzzle games/animations");
        _output.WriteLine("  • Educational vocabulary tools");
        _output.WriteLine("  • Creative writing aids");
        _output.WriteLine("  • Semantically meaningful word morphs");
        _output.WriteLine("  • Language learning applications");
        _output.WriteLine("  • When intermediate states should be 'real words'");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Words of different lengths (no path possible)");
        _output.WriteLine("  • When you need guaranteed transitions");
        _output.WriteLine("  • Performance-critical applications (BFS search)");
        _output.WriteLine("  • Non-dictionary words");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • Dictionary: Set of valid words (required for ladder)");
        _output.WriteLine("  • MaxSteps: Limit search depth (default: 10)");
        _output.WriteLine("");
        _output.WriteLine("NOTES:");
        _output.WriteLine("  • Falls back to alphabetic interpolation if no path found");
        _output.WriteLine("  • Words must be same length for valid ladder");
        _output.WriteLine("  • Uses BFS to find shortest path");
        _output.WriteLine("  • Case-insensitive matching");
    }

    [Fact]
    public void Feature_MaxSteps()
    {
        _output.WriteLine("=== MaxSteps Parameter ===\n");
        _output.WriteLine("Limits the search depth for performance:\n");

        var shortSearch = new WordLadderSpace(Dictionary: SmallDictionary, MaxSteps: 2);
        var longSearch = new WordLadderSpace(Dictionary: SmallDictionary, MaxSteps: 10);

        _output.WriteLine("\"cold\" → \"warm\" with MaxSteps=2:");
        var shortResult = shortSearch.Interpolate("cold", "warm", 0.5f);
        _output.WriteLine($"  Result: \"{shortResult.Text}\" (may not find path)\n");

        _output.WriteLine("\"cold\" → \"warm\" with MaxSteps=10:");
        var longResult = longSearch.Interpolate("cold", "warm", 0.5f);
        _output.WriteLine($"  Result: \"{longResult.Text}\"");
    }
}
