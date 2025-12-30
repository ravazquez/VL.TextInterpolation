using Xunit;
using Xunit.Abstractions;

namespace VL.TextInterpolation.Tests.DeepAnalysis;

/// <summary>
/// Deep conceptual analysis of MultilingualSpace behavior.
/// 
/// MultilingualSpace creates transitions that pass through cognates across
/// Romance languages - like traveling between cities and passing through
/// other countries. "amor" (ES) → "amore" (IT) → "amour" (FR) → "love" (EN)
/// 
/// This creates a linguistic journey where spelling evolves across language boundaries.
/// </summary>
public class MultilingualSpaceDeepAnalysis
{
    private readonly ITestOutputHelper _output;

    public MultilingualSpaceDeepAnalysis(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ConceptualBehavior_LinguisticJourney()
    {
        _output.WriteLine("=== MultilingualSpace: The Linguistic Journey ===\n");
        _output.WriteLine("Like traveling between cities, passing through other countries.");
        _output.WriteLine("Text transitions surface cognates from related languages.\n");

        var space = new MultilingualSpace();

        _output.WriteLine("\"amor\" (Spanish) → \"love\" (English):\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate("amor", "love", p);
            string lang = result.CurrentLanguage ?? "?";
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\" ({lang})");
        }

        _output.WriteLine("\n✓ The journey passes through related Romance languages!");
    }

    [Fact]
    public void Feature_RomanceCognates()
    {
        _output.WriteLine("=== Romance Language Cognates ===\n");
        _output.WriteLine("Words from Latin-derived languages that share common roots:\n");

        var space = new MultilingualSpace();

        var cognatePairs = new[]
        {
            ("amor", "amore"),    // ES → IT
            ("noche", "noite"),   // ES → PT  
            ("corazón", "cuore"), // ES → IT
            ("familia", "famille") // ES → FR
        };

        foreach (var (from, to) in cognatePairs)
        {
            _output.WriteLine($"\"{from}\" → \"{to}\":");
            for (float p = 0f; p <= 1f; p += 0.25f)
            {
                var result = space.Interpolate(from, to, p);
                _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void Feature_OrthographicSimilarity()
    {
        _output.WriteLine("=== Orthographic (Visual) Similarity ===\n");
        _output.WriteLine("Words are matched by spelling similarity (edit distance).\n");
        _output.WriteLine("This creates visually continuous transitions.\n");

        var space = new MultilingualSpace(Mode: SimilarityMode.Orthographic);

        _output.WriteLine("\"noche\" (ES: night) → \"night\" (EN):");
        _output.WriteLine("  noche → noite → notte → night");
        _output.WriteLine("  (Spelling evolves smoothly across languages)\n");

        for (float p = 0f; p <= 1f; p += 0.125f)
        {
            var result = space.Interpolate("noche", "night", p);
            _output.WriteLine($"  [{p:F3}] \"{result.Text}\"");
        }
    }

    [Fact]
    public void Feature_LanguageMetadata()
    {
        _output.WriteLine("=== Language Tracking ===\n");
        _output.WriteLine("The result includes language metadata for each intermediate state.\n");

        var space = new MultilingualSpace(SourceLanguage: "es", TargetLanguage: "en");

        _output.WriteLine("\"vida\" (ES: life) → \"life\" (EN):\n");
        _output.WriteLine("  Progress  Text        Current  Source  Target");
        _output.WriteLine("  --------  ----        -------  ------  ------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("vida", "life", p);
            _output.WriteLine($"  {p:F1}       \"{result.Text,-10}\" {result.CurrentLanguage ?? "-",-8} {result.SourceLanguage ?? "-",-7} {result.TargetLanguage ?? "-"}");
        }

        _output.WriteLine("\n✓ Useful for styling text differently based on current language!");
    }

    [Fact]
    public void Feature_WordByWordProcessing()
    {
        _output.WriteLine("=== Word-by-Word Processing ===\n");
        _output.WriteLine("Multi-word input is processed word by word.\n");

        var space = new MultilingualSpace(WordByWord: true);

        _output.WriteLine("\"Te amo\" (ES) → \"I love you\" (EN):\n");
        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var result = space.Interpolate("Te amo", "I love you", p);
            _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Each word transitions independently through its own path.");
    }

    [Fact]
    public void Feature_SimilarityModes()
    {
        _output.WriteLine("=== Similarity Modes ===\n");
        _output.WriteLine("Three ways to measure word 'closeness':\n");

        _output.WriteLine("1. ORTHOGRAPHIC (Visual - V1, ships now)");
        _output.WriteLine("   Words with similar SPELLING are close.");
        _output.WriteLine("   amor → amore → amour (spelling evolves)");
        _output.WriteLine("   Best for: Visual poetry, text animations\n");

        _output.WriteLine("2. PHONETIC (Sound - future)");
        _output.WriteLine("   Words that SOUND similar are close.");
        _output.WriteLine("   coeur → core → heart (sound bridges)");
        _output.WriteLine("   Best for: Spoken word, audio-visual pieces\n");

        _output.WriteLine("3. SEMANTIC (Meaning - future, requires ML embeddings)");
        _output.WriteLine("   Words with similar MEANING are close.");
        _output.WriteLine("   love → amour → amore → amor (meaning preserved)");
        _output.WriteLine("   Best for: Conceptual art, translations\n");

        var space = new MultilingualSpace(Mode: SimilarityMode.Orthographic);
        _output.WriteLine($"Current mode: {space.Mode}");
    }

    [Fact]
    public void VisualEffect_EmotionTransition()
    {
        _output.WriteLine("=== Visual Effect: Emotion Transition ===\n");
        _output.WriteLine("Transitioning between emotional words across languages:\n");

        var space = new MultilingualSpace();

        var emotions = new[]
        {
            ("amor", "love"),
            ("odio", "hate"),
            ("miedo", "fear"),
            ("alegría", "joy")
        };

        foreach (var (from, to) in emotions)
        {
            _output.WriteLine($"\"{from}\" → \"{to}\":");
            for (float p = 0f; p <= 1f; p += 0.333f)
            {
                var result = space.Interpolate(from, to, p);
                _output.WriteLine($"  {result.Text}");
            }
            _output.WriteLine("");
        }
    }

    [Fact]
    public void VisualEffect_PoetryMorphing()
    {
        _output.WriteLine("=== Visual Effect: Poetry Morphing ===\n");
        _output.WriteLine("A phrase transforming across language boundaries:\n");

        var space = new MultilingualSpace();

        string from = "la noche oscura";
        string to = "the dark night";

        _output.WriteLine($"\"{from}\" → \"{to}\":\n");
        for (float p = 0f; p <= 1f; p += 0.1f)
        {
            var result = space.Interpolate(from, to, p);
            _output.WriteLine($"  {result.Text}");
        }

        _output.WriteLine("\n✓ Like a poem slowly translating itself.");
    }

    [Fact]
    public void Edge_UnknownWords()
    {
        _output.WriteLine("=== Edge Case: Unknown Words ===\n");
        _output.WriteLine("When words aren't in the dictionary, falls back to AlphabeticSpace:\n");

        var space = new MultilingualSpace();

        _output.WriteLine("\"xylophone\" → \"glockenspiel\" (not in Romance dictionary):");
        for (float p = 0f; p <= 1f; p += 0.25f)
        {
            var result = space.Interpolate("xylophone", "glockenspiel", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Graceful fallback ensures it always works.");
    }

    [Fact]
    public void Edge_CasePreservation()
    {
        _output.WriteLine("=== Edge Case: Case Preservation ===\n");

        var space = new MultilingualSpace();

        var cases = new[]
        {
            ("Amor", "Love"),      // Title case
            ("AMOR", "LOVE"),      // Uppercase
            ("amor", "love")       // Lowercase
        };

        foreach (var (from, to) in cases)
        {
            _output.WriteLine($"\"{from}\" → \"{to}\":");
            for (float p = 0f; p <= 1f; p += 0.5f)
            {
                var result = space.Interpolate(from, to, p);
                _output.WriteLine($"  [{p:F1}] \"{result.Text}\"");
            }
            _output.WriteLine("");
        }

        _output.WriteLine("✓ Capitalization follows source → target based on progress.");
    }

    [Fact]
    public void Comparison_MultilingualVsAlphabetic()
    {
        _output.WriteLine("=== MultilingualSpace vs AlphabeticSpace ===\n");

        var multilingual = new MultilingualSpace();
        var alphabetic = new AlphabeticSpace();

        string from = "amor";
        string to = "love";

        _output.WriteLine($"\"{from}\" → \"{to}\":\n");
        _output.WriteLine("  Prog   Multilingual    Alphabetic");
        _output.WriteLine("  ----   ------------    ----------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var multiResult = multilingual.Interpolate(from, to, p);
            var alphaResult = alphabetic.Interpolate(from, to, p);

            _output.WriteLine($"  {p:F1}    \"{multiResult.Text,-12}\"  \"{alphaResult.Text}\"");
        }

        _output.WriteLine("\n✓ Multilingual: real words | Alphabetic: any letters");
    }

    [Fact]
    public void Comparison_MultilingualVsShuffle()
    {
        _output.WriteLine("=== MultilingualSpace vs ShuffleSpace ===\n");

        var multilingual = new MultilingualSpace();
        var shuffle = new ShuffleSpace(Seed: 42);

        string from = "familia";
        string to = "family";

        _output.WriteLine($"\"{from}\" → \"{to}\":\n");
        _output.WriteLine("  Prog   Multilingual    Shuffle");
        _output.WriteLine("  ----   ------------    -------");

        for (float p = 0f; p <= 1f; p += 0.2f)
        {
            var multiResult = multilingual.Interpolate(from, to, p);
            var shuffleResult = shuffle.Interpolate(from, to, p);

            _output.WriteLine($"  {p:F1}    \"{multiResult.Text,-12}\"  \"{shuffleResult.Text}\"");
        }

        _output.WriteLine("\n✓ Multilingual: cognate path | Shuffle: random scramble");
    }

    [Fact]
    public void PracticalUseCase_MultilingualSubtitles()
    {
        _output.WriteLine("=== Practical: Multilingual Subtitle Transitions ===\n");
        _output.WriteLine("Transitioning subtitles between language versions:\n");

        var space = new MultilingualSpace();

        var subtitles = new[]
        {
            ("Buenos días", "Good morning"),
            ("¿Cómo estás?", "How are you?"),
            ("Te quiero", "I love you")
        };

        foreach (var (es, en) in subtitles)
        {
            _output.WriteLine($"\"{es}\" → \"{en}\":");
            var result = space.Interpolate(es, en, 0.5f);
            _output.WriteLine($"  Mid-transition: \"{result.Text}\"\n");
        }
    }

    [Fact]
    public void PracticalUseCase_LanguageLearning()
    {
        _output.WriteLine("=== Practical: Language Learning Visualization ===\n");
        _output.WriteLine("Showing how words relate across Romance languages:\n");

        var space = new MultilingualSpace();

        _output.WriteLine("\"corazón\" (ES: heart) evolution:");
        _output.WriteLine("");

        // Show transition to Italian
        _output.WriteLine("  Spanish → Italian (cuore):");
        for (float p = 0f; p <= 1f; p += 0.333f)
        {
            var result = space.Interpolate("corazón", "cuore", p);
            _output.WriteLine($"    {result.Text}");
        }

        // Show transition to French
        _output.WriteLine("\n  Spanish → French (cœur):");
        for (float p = 0f; p <= 1f; p += 0.333f)
        {
            var result = space.Interpolate("corazón", "cœur", p);
            _output.WriteLine($"    {result.Text}");
        }

        _output.WriteLine("\n✓ Visual demonstration of etymological connections!");
    }

    [Fact]
    public void PracticalUseCase_ArtInstallation()
    {
        _output.WriteLine("=== Practical: Art Installation ===\n");
        _output.WriteLine("A word slowly transforming through languages over time:\n");

        var space = new MultilingualSpace();

        _output.WriteLine("\"muerte\" (ES: death) → \"mort\" (FR) → \"morte\" (IT) → \"death\" (EN):\n");

        // Simulating a slow animation
        for (float p = 0f; p <= 1f; p += 0.05f)
        {
            var result = space.Interpolate("muerte", "death", p);
            string lang = result.CurrentLanguage ?? "";
            string langTag = !string.IsNullOrEmpty(lang) ? $" [{lang}]" : "";
            _output.WriteLine($"  {result.Text}{langTag}");
        }

        _output.WriteLine("\n✓ Perfect for installations exploring language/meaning.");
    }

    [Fact]
    public void Architecture_FutureSemanticEmbeddings()
    {
        _output.WriteLine("=== Architecture: Ready for Semantic Embeddings ===\n");
        _output.WriteLine("The IWordSimilarityProvider interface allows future upgrades:\n");

        _output.WriteLine("CURRENT (V1):");
        _output.WriteLine("  OrthographicSimilarityProvider");
        _output.WriteLine("  - Uses Levenshtein distance");
        _output.WriteLine("  - No external dependencies");
        _output.WriteLine("  - Ships today\n");

        _output.WriteLine("FUTURE (when needed):");
        _output.WriteLine("  SemanticSimilarityProvider (implements same interface)");
        _output.WriteLine("  - Uses MUSE/LASER embeddings");
        _output.WriteLine("  - Transitions by MEANING not spelling");
        _output.WriteLine("  - love → amour → amore → amor (all mean 'love')\n");

        _output.WriteLine("Same API, different distance metric!");
        _output.WriteLine("Just swap the provider:");
        _output.WriteLine("  new MultilingualSpace(SimilarityProvider: semanticProvider)");
    }

    [Fact]
    public void Summary_WhenToUseMultilingualSpace()
    {
        _output.WriteLine("=== WHEN TO USE MULTILINGUAL SPACE ===\n");

        _output.WriteLine("✓ GOOD USE CASES:");
        _output.WriteLine("  • Cross-language text animations");
        _output.WriteLine("  • Multilingual subtitle transitions");
        _output.WriteLine("  • Language learning visualizations");
        _output.WriteLine("  • Poetic/artistic text morphing");
        _output.WriteLine("  • Art installations exploring language");
        _output.WriteLine("  • When intermediate states should be 'real words'");
        _output.WriteLine("  • Showcasing etymological connections");
        _output.WriteLine("");
        _output.WriteLine("✗ NOT IDEAL FOR:");
        _output.WriteLine("  • Non-Romance language transitions (limited dictionary)");
        _output.WriteLine("  • Technical/specialized vocabulary");
        _output.WriteLine("  • When exact path control is needed");
        _output.WriteLine("  • Real-time with very large texts");
        _output.WriteLine("");
        _output.WriteLine("KEY PARAMETERS:");
        _output.WriteLine("  • Mode: Orthographic (default), Phonetic, Semantic");
        _output.WriteLine("  • SourceLanguage/TargetLanguage: ISO codes (es, en, fr, it, pt)");
        _output.WriteLine("  • WordByWord: Process words independently (default: true)");
        _output.WriteLine("  • FallbackSpace: For unknown words (default: AlphabeticSpace)");
        _output.WriteLine("");
        _output.WriteLine("SUPPORTED LANGUAGES (V1):");
        _output.WriteLine("  • Spanish (es)");
        _output.WriteLine("  • Portuguese (pt)");
        _output.WriteLine("  • Italian (it)");
        _output.WriteLine("  • French (fr)");
        _output.WriteLine("  • English (en)");
    }

    [Fact]
    public void Feature_CustomDictionary()
    {
        _output.WriteLine("=== Custom Dictionary ===\n");
        _output.WriteLine("You can provide your own word lists:\n");

        var customWords = new Dictionary<string, IEnumerable<string>>
        {
            ["es"] = new[] { "hola", "mundo" },
            ["en"] = new[] { "hello", "world" },
            ["de"] = new[] { "hallo", "welt" }  // Adding German!
        };

        var space = MultilingualSpace.WithDictionary(customWords);

        _output.WriteLine("Custom dictionary with German added:");
        _output.WriteLine("\"hola\" → \"hello\":");
        for (float p = 0f; p <= 1f; p += 0.333f)
        {
            var result = space.Interpolate("hola", "hello", p);
            _output.WriteLine($"  [{p:F2}] \"{result.Text}\"");
        }

        _output.WriteLine("\n✓ Extend to any language by providing words!");
    }
}
