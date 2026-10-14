using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Semantic (docs/DESIGN.md §11): closeness by meaning via word embeddings. Uses a tiny
/// synthetic 2-D "meaning space" (animals vs vehicles) so the tests need no real embedding data.
/// </summary>
public class SemanticTests
{
    private static WordVectors Sample()
    {
        var v = new WordVectors();
        // x = "animal-ness", y = "vehicle-ness"
        v.Add("cat", "en", new[] { 1f, 0f });
        v.Add("dog", "en", new[] { 0.9f, 0.1f });
        v.Add("kitten", "en", new[] { 0.95f, 0.05f });
        v.Add("car", "en", new[] { 0f, 1f });
        v.Add("truck", "en", new[] { 0.1f, 0.9f });
        return v;
    }

    [Fact]
    public void Closer_in_meaning_is_smaller_distance()
    {
        var space = new Semantic(Sample());
        Assert.Equal(0f, space.Distance("cat", "cat"));
        Assert.True(space.Distance("cat", "dog") < space.Distance("cat", "car"));
    }

    [Fact]
    public void Proposes_nearest_by_meaning()
    {
        var space = new Semantic(Sample());
        var nearest = space.Propose("cat", 2).ToList();

        Assert.Contains("kitten", nearest);   // closest in meaning to cat
        Assert.NotEqual("car", nearest[0]);   // a vehicle is not the nearest neighbor
    }

    [Fact]
    public void Unknown_word_has_no_data()
    {
        var space = new Semantic(Sample());
        Assert.Empty(space.Propose("airplane", 5));   // no vector → can't propose
        Assert.Equal(1f, space.Distance("airplane", "cat"));
    }

    [Fact]
    public void Lerps_through_meaning_to_the_target()
    {
        var v = Sample();
        v.Add("pet", "en", new[] { 0.7f, 0.3f });       // bridge words between the clusters
        v.Add("vehicle", "en", new[] { 0.3f, 0.7f });

        var lerp = new TextLerp("cat", "car", new Navigator(new Semantic(v)));
        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("car", lerp.Sample(1f).Text);
    }

    [Fact]
    public void Lerp_over_a_language_aware_space_carries_per_word_languages()
    {
        var v = new WordVectors();
        v.Add("cat", "en", new[] { 1f, 0f });
        v.Add("gato", "es", new[] { 0.95f, 0.05f });
        v.Add("perro", "es", new[] { 0.6f, 0.4f });
        v.Add("dog", "en", new[] { 0.5f, 0.5f });

        var lerp = new TextLerp("cat", "dog", new Navigator(new Semantic(v)));

        var start = lerp.Sample(0f);
        var langs = start.Get<Results.LanguageResult>();
        Assert.NotNull(langs);
        Assert.Equal("cat", langs!.Words[0].Word);
        Assert.Equal("en", Assert.Single(langs.Words[0].Languages));

        // Whatever word is rendered mid-journey, its language rides along.
        var mid = lerp.Sample(0.5f).Get<Results.LanguageResult>();
        Assert.NotNull(mid);
        Assert.Single(mid!.Words);
    }

    [Fact]
    public void Loader_parses_numberbatch_keys_and_subsets_by_language()
    {
        const string data =
            "3 2\n" +              // header
            "/c/en/cat 1 0\n" +
            "/c/en/dog 0.9 0.1\n" +
            "/c/es/gato 1 0\n";

        using var reader = new StringReader(data);
        var en = SemanticSources.ReadNumberbatch(reader, languages: new[] { "en" });

        Assert.Equal(2, en.Count);
        Assert.True(en.Contains("cat"));
        Assert.False(en.Contains("gato"));   // filtered out (es)
        Assert.Equal("en", Assert.Single(en.LanguagesOf("cat")));
    }

    [Fact]
    public void Loader_respects_per_language_allowlists()
    {
        const string data =
            "/c/en/cat 1 0\n" +
            "/c/en/dog 0.9 0.1\n" +
            "/c/es/gato 0.95 0.05\n" +
            "/c/es/perro 0.85 0.15\n";

        var allow = new Dictionary<string, ISet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cat" },
            ["es"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "perro" },
        };

        using var reader = new StringReader(data);
        var subset = SemanticSources.ReadNumberbatch(reader, wordsByLanguage: allow);

        Assert.Equal(2, subset.Count);
        Assert.True(subset.Contains("cat"));    // allowed for en
        Assert.True(subset.Contains("perro"));  // allowed for es
        Assert.False(subset.Contains("dog"));   // not in en's allowlist
        Assert.False(subset.Contains("gato"));  // not in es's allowlist
    }

    [Fact]
    public void ForLanguages_restricts_the_space_to_the_selection()
    {
        var store = new WordVectors();
        store.Add("cat", "en", new[] { 1f, 0f });
        store.Add("dog", "en", new[] { 0.9f, 0.1f });
        store.Add("gato", "es", new[] { 0.95f, 0.05f });
        store.Add("hund", "de", new[] { 0.85f, 0.15f });
        var space = new Semantic(store, buildIndex: false);

        var enOnly = space.ForLanguages("en");
        Assert.Equal(2, enOnly.Elements.Count);
        Assert.True(enOnly.Vectors.Contains("cat"));
        Assert.False(enOnly.Vectors.Contains("gato"));
        Assert.False(enOnly.Vectors.Contains("hund"));

        var esEn = space.ForLanguages("es", "en");
        Assert.Equal(3, esEn.Elements.Count);
        Assert.True(esEn.Vectors.Contains("gato"));
        Assert.False(esEn.Vectors.Contains("hund")); // German cannot leak: it is not in the space

        // Same vectors, same quality — a selection, not a different vocabulary.
        Assert.Equal(space.Distance("cat", "gato"), esEn.Distance("cat", "gato"));
        Assert.All(esEn.Propose("cat", 5), w => Assert.True(esEn.Vectors.Contains(w)));
    }

    [Fact]
    public void Loader_keeps_pos_tagged_terms_instead_of_dropping_them()
    {
        // POS-tagged ConceptNet exports use "/c/<lang>/<term>/<pos>"; the term must survive
        // (first-seen sense wins), not be rejected as a non-word for containing a slash.
        const string data =
            "/c/en/cat/n 1 0\n" +
            "/c/en/cat/v 0.8 0.2\n" +
            "/c/en/dog 0.9 0.1\n";

        using var reader = new StringReader(data);
        var vectors = SemanticSources.ReadNumberbatch(reader, languages: new[] { "en" });

        Assert.Equal(2, vectors.Count);
        Assert.True(vectors.Contains("cat"));
        Assert.True(vectors.Contains("dog"));
    }

    [Fact]
    public void Loader_blocklist_vetoes_a_word_only_in_its_own_language()
    {
        // "sotto" is subtitle noise in English but a real Italian word ("under"): an English
        // veto must leave the Italian reading untouched.
        const string data =
            "/c/en/cat 1 0\n" +
            "/c/en/sotto 0.9 0.1\n" +
            "/c/it/sotto 0.8 0.2\n" +
            "/c/it/gatto 0.95 0.05\n";

        var vetoes = new Dictionary<string, ISet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "sotto" },
        };
        using var reader = new StringReader(data);
        var vectors = SemanticSources.ReadNumberbatch(reader, excludeByLanguage: vetoes);

        Assert.True(vectors.Contains("cat"));
        Assert.True(vectors.Contains("gatto"));
        Assert.Equal(new[] { "it" }, vectors.LanguagesOf("sotto")); // English reading gone, Italian kept
    }

    [Fact]
    public void Loader_reads_the_published_gzip_archive_directly()
    {
        const string data = "/c/en/cat 1 0\n/c/es/gato 0.95 0.05\n/c/de/katze 0.9 0.1\n";
        string path = Path.Combine(Path.GetTempPath(), $"nb-{Guid.NewGuid():N}.txt.gz");
        try
        {
            using (var file = File.Create(path))
            using (var gzip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            using (var writer = new StreamWriter(gzip))
                writer.Write(data);

            var vectors = SemanticSources.ReadNumberbatch(path, languages: new[] { "en", "es" });
            Assert.Equal(2, vectors.Count);
            Assert.True(vectors.Contains("cat"));
            Assert.True(vectors.Contains("gato"));
            Assert.False(vectors.Contains("katze")); // not selected
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Loader_maxWords_caps_the_vocabulary()
    {
        const string data = "/c/en/cat 1 0\n/c/en/dog 0.9 0.1\n/c/en/car 0 1\n";
        using var reader = new StringReader(data);

        Assert.Equal(2, SemanticSources.ReadNumberbatch(reader, maxWords: 2).Count);
    }

    [Fact]
    public void Loader_singleWordsOnly_gates_compound_nodes()
    {
        const string data = "/c/en/cat 1 0\n/c/en/pet_animal 0.9 0.1\n";

        using (var reader = new StringReader(data))
            Assert.False(SemanticSources.ReadNumberbatch(reader).Contains("pet_animal"));

        using (var reader = new StringReader(data))
            Assert.True(SemanticSources.ReadNumberbatch(reader, singleWordsOnly: false).Contains("pet_animal"));
    }

    [Fact]
    public void Same_spelling_across_languages_keeps_every_reading()
    {
        // "gift" exists in English (present) and German (poison) — a false friend. Languages
        // combine symmetrically: BOTH readings live in the space, no priority, no owner, and
        // the journey engages whichever reading fits by proximity.
        const string data =
            "/c/de/gift 0 1\n" +
            "/c/en/gift 1 0\n" +
            "/c/en/present 0.9 0.1\n" +
            "/c/de/poison 0.05 0.95\n";

        using var reader = new StringReader(data);
        var store = SemanticSources.ReadNumberbatch(reader, languages: new[] { "en", "de" });

        // The spelling belongs to multiple languages — tagged honestly as such.
        // The spelling belongs to BOTH languages — the full set, nothing stripped.
        Assert.Equal(new[] { "de", "en" }, store.LanguagesOf("gift").OrderBy(l => l).ToArray());

        // BOTH readings are engaged, each by the neighborhood that fits it.
        Assert.True(store.Distance("gift", "present") < 0.2f,
            $"the English reading should be near present, got {store.Distance("gift", "present")}");
        Assert.True(store.Distance("gift", "poison") < 0.2f,
            $"the German reading should be near poison, got {store.Distance("gift", "poison")}");

        // Load order means nothing: the reversed file gives identical distances.
        const string reversed =
            "/c/en/gift 1 0\n" +
            "/c/de/gift 0 1\n" +
            "/c/en/present 0.9 0.1\n" +
            "/c/de/poison 0.05 0.95\n";
        using var reader2 = new StringReader(reversed);
        var store2 = SemanticSources.ReadNumberbatch(reader2, languages: new[] { "de", "en" });
        Assert.Equal(store.Distance("gift", "present"), store2.Distance("gift", "present"));
        Assert.Equal(store.Distance("gift", "poison"), store2.Distance("gift", "poison"));
    }

    [Fact]
    public void Every_reading_names_its_language()
    {
        var store = new WordVectors();
        Assert.Throws<ArgumentException>(() => store.Add("cat", "", new[] { 1f, 0f }));
        Assert.Throws<ArgumentException>(() => store.Add("cat", "  ", new[] { 1f, 0f }));

        // A Numberbatch key without a language (the per-language releases' bare terms) is refused.
        using var bare = new StringReader("cat 1 0\n");
        Assert.Throws<InvalidDataException>(() => SemanticSources.ReadNumberbatch(bare));
        using var noTerm = new StringReader("/c/en 1 0\n");
        Assert.Throws<InvalidDataException>(() => SemanticSources.ReadNumberbatch(noTerm));
    }
}
