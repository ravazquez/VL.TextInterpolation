namespace VL.TextInterpolation;

/// <summary>
/// Built-in multilingual dictionaries for Romance languages and English.
/// These curated word lists enable beautiful orthographic transitions across languages.
/// 
/// <para>
/// Organized by semantic concepts to ensure meaningful paths exist between related words.
/// </para>
/// </summary>
public static class MultilingualDictionaries
{
    /// <summary>
    /// Default Romance languages dictionary with ~500 common words.
    /// Includes: Spanish (es), Portuguese (pt), Italian (it), French (fr), English (en)
    /// </summary>
    public static OrthographicSimilarityProvider Romance => _romanceLazy.Value;
    
    private static readonly Lazy<OrthographicSimilarityProvider> _romanceLazy = 
        new(() => OrthographicSimilarityProvider.FromDictionary(RomanceWords));
    
    /// <summary>
    /// Raw word lists by language for the Romance dictionary.
    /// Uses lazy initialization to ensure word arrays are initialized first.
    /// </summary>
    public static IReadOnlyDictionary<string, IEnumerable<string>> RomanceWords => _romanceWordsLazy.Value;
    
    private static readonly Lazy<IReadOnlyDictionary<string, IEnumerable<string>>> _romanceWordsLazy = 
        new(() => new Dictionary<string, IEnumerable<string>>
        {
            ["es"] = SpanishWords!,
            ["pt"] = PortugueseWords!,
            ["it"] = ItalianWords!,
            ["fr"] = FrenchWords!,
            ["en"] = EnglishWords!
        });
    
    // ═══════════════════════════════════════════════════════════════════
    // EMOTIONS & FEELINGS
    // ═══════════════════════════════════════════════════════════════════
    
    private static readonly string[] SpanishWords = new[]
    {
        // Emotions
        "amor", "odio", "miedo", "alegría", "tristeza", "felicidad", "pasión", "esperanza",
        "ira", "paz", "calma", "ansiedad", "terror", "horror", "placer", "dolor",
        
        // People & Relationships
        "familia", "madre", "padre", "hermano", "hermana", "hijo", "hija", "amigo", "amiga",
        "persona", "hombre", "mujer", "niño", "niña", "bebé", "abuelo", "abuela",
        
        // Nature
        "sol", "luna", "estrella", "cielo", "tierra", "mar", "río", "montaña", "bosque",
        "flor", "árbol", "agua", "fuego", "aire", "noche", "día", "luz", "sombra",
        
        // Time
        "tiempo", "hora", "minuto", "segundo", "año", "mes", "semana", "momento", "eternidad",
        "pasado", "presente", "futuro", "siempre", "nunca", "ahora", "ayer", "mañana",
        
        // Body
        "corazón", "alma", "mente", "cuerpo", "mano", "ojo", "boca", "cabeza", "pie",
        "sangre", "hueso", "piel", "pelo", "dedo", "brazo", "pierna", "cara", "nariz",
        
        // Abstract concepts
        "vida", "muerte", "verdad", "mentira", "libertad", "justicia", "razón", "sueño",
        "destino", "suerte", "arte", "música", "poesía", "belleza", "silencio", "voz",
        
        // Colors
        "rojo", "azul", "verde", "amarillo", "negro", "blanco", "rosa", "naranja",
        "violeta", "gris", "dorado", "plateado", "oscuro", "claro", "color",
        
        // Common verbs (infinitive)
        "amar", "odiar", "vivir", "morir", "pensar", "sentir", "ver", "oír",
        "hablar", "escuchar", "caminar", "correr", "dormir", "soñar", "crear", "destruir",
        
        // Food & Drink
        "pan", "vino", "agua", "leche", "carne", "fruta", "sal", "azúcar",
        "café", "té", "queso", "huevo", "pescado", "arroz", "aceite",
        
        // Places
        "casa", "ciudad", "país", "mundo", "calle", "plaza", "iglesia", "escuela",
        "hospital", "mercado", "jardín", "parque", "puente", "torre", "castillo"
    };
    
    private static readonly string[] PortugueseWords = new[]
    {
        // Emotions
        "amor", "ódio", "medo", "alegria", "tristeza", "felicidade", "paixão", "esperança",
        "ira", "paz", "calma", "ansiedade", "terror", "horror", "prazer", "dor",
        
        // People & Relationships  
        "família", "mãe", "pai", "irmão", "irmã", "filho", "filha", "amigo", "amiga",
        "pessoa", "homem", "mulher", "menino", "menina", "bebê", "avô", "avó",
        
        // Nature
        "sol", "lua", "estrela", "céu", "terra", "mar", "rio", "montanha", "floresta",
        "flor", "árvore", "água", "fogo", "ar", "noite", "dia", "luz", "sombra",
        
        // Time
        "tempo", "hora", "minuto", "segundo", "ano", "mês", "semana", "momento", "eternidade",
        "passado", "presente", "futuro", "sempre", "nunca", "agora", "ontem", "amanhã",
        
        // Body
        "coração", "alma", "mente", "corpo", "mão", "olho", "boca", "cabeça", "pé",
        "sangue", "osso", "pele", "cabelo", "dedo", "braço", "perna", "cara", "nariz",
        
        // Abstract concepts
        "vida", "morte", "verdade", "mentira", "liberdade", "justiça", "razão", "sonho",
        "destino", "sorte", "arte", "música", "poesia", "beleza", "silêncio", "voz",
        
        // Colors
        "vermelho", "azul", "verde", "amarelo", "preto", "branco", "rosa", "laranja",
        "violeta", "cinza", "dourado", "prateado", "escuro", "claro", "cor",
        
        // Common verbs
        "amar", "odiar", "viver", "morrer", "pensar", "sentir", "ver", "ouvir",
        "falar", "escutar", "caminhar", "correr", "dormir", "sonhar", "criar", "destruir",
        
        // Food & Drink
        "pão", "vinho", "água", "leite", "carne", "fruta", "sal", "açúcar",
        "café", "chá", "queijo", "ovo", "peixe", "arroz", "azeite",
        
        // Places
        "casa", "cidade", "país", "mundo", "rua", "praça", "igreja", "escola",
        "hospital", "mercado", "jardim", "parque", "ponte", "torre", "castelo"
    };
    
    private static readonly string[] ItalianWords = new[]
    {
        // Emotions
        "amore", "odio", "paura", "gioia", "tristezza", "felicità", "passione", "speranza",
        "ira", "pace", "calma", "ansia", "terrore", "orrore", "piacere", "dolore",
        
        // People & Relationships
        "famiglia", "madre", "padre", "fratello", "sorella", "figlio", "figlia", "amico", "amica",
        "persona", "uomo", "donna", "bambino", "bambina", "bebè", "nonno", "nonna",
        
        // Nature
        "sole", "luna", "stella", "cielo", "terra", "mare", "fiume", "montagna", "foresta",
        "fiore", "albero", "acqua", "fuoco", "aria", "notte", "giorno", "luce", "ombra",
        
        // Time
        "tempo", "ora", "minuto", "secondo", "anno", "mese", "settimana", "momento", "eternità",
        "passato", "presente", "futuro", "sempre", "mai", "adesso", "ieri", "domani",
        
        // Body
        "cuore", "anima", "mente", "corpo", "mano", "occhio", "bocca", "testa", "piede",
        "sangue", "osso", "pelle", "capello", "dito", "braccio", "gamba", "faccia", "naso",
        
        // Abstract concepts
        "vita", "morte", "verità", "bugia", "libertà", "giustizia", "ragione", "sogno",
        "destino", "fortuna", "arte", "musica", "poesia", "bellezza", "silenzio", "voce",
        
        // Colors
        "rosso", "blu", "verde", "giallo", "nero", "bianco", "rosa", "arancione",
        "viola", "grigio", "dorato", "argentato", "scuro", "chiaro", "colore",
        
        // Common verbs
        "amare", "odiare", "vivere", "morire", "pensare", "sentire", "vedere", "udire",
        "parlare", "ascoltare", "camminare", "correre", "dormire", "sognare", "creare", "distruggere",
        
        // Food & Drink
        "pane", "vino", "acqua", "latte", "carne", "frutta", "sale", "zucchero",
        "caffè", "tè", "formaggio", "uovo", "pesce", "riso", "olio",
        
        // Places
        "casa", "città", "paese", "mondo", "strada", "piazza", "chiesa", "scuola",
        "ospedale", "mercato", "giardino", "parco", "ponte", "torre", "castello"
    };
    
    private static readonly string[] FrenchWords = new[]
    {
        // Emotions
        "amour", "haine", "peur", "joie", "tristesse", "bonheur", "passion", "espoir",
        "colère", "paix", "calme", "anxiété", "terreur", "horreur", "plaisir", "douleur",
        
        // People & Relationships
        "famille", "mère", "père", "frère", "sœur", "fils", "fille", "ami", "amie",
        "personne", "homme", "femme", "garçon", "fille", "bébé", "grandpère", "grandmère",
        
        // Nature
        "soleil", "lune", "étoile", "ciel", "terre", "mer", "fleuve", "montagne", "forêt",
        "fleur", "arbre", "eau", "feu", "air", "nuit", "jour", "lumière", "ombre",
        
        // Time
        "temps", "heure", "minute", "seconde", "année", "mois", "semaine", "moment", "éternité",
        "passé", "présent", "futur", "toujours", "jamais", "maintenant", "hier", "demain",
        
        // Body
        "cœur", "âme", "esprit", "corps", "main", "œil", "bouche", "tête", "pied",
        "sang", "os", "peau", "cheveu", "doigt", "bras", "jambe", "visage", "nez",
        
        // Abstract concepts
        "vie", "mort", "vérité", "mensonge", "liberté", "justice", "raison", "rêve",
        "destin", "chance", "art", "musique", "poésie", "beauté", "silence", "voix",
        
        // Colors
        "rouge", "bleu", "vert", "jaune", "noir", "blanc", "rose", "orange",
        "violet", "gris", "doré", "argenté", "sombre", "clair", "couleur",
        
        // Common verbs
        "aimer", "haïr", "vivre", "mourir", "penser", "sentir", "voir", "entendre",
        "parler", "écouter", "marcher", "courir", "dormir", "rêver", "créer", "détruire",
        
        // Food & Drink
        "pain", "vin", "eau", "lait", "viande", "fruit", "sel", "sucre",
        "café", "thé", "fromage", "œuf", "poisson", "riz", "huile",
        
        // Places
        "maison", "ville", "pays", "monde", "rue", "place", "église", "école",
        "hôpital", "marché", "jardin", "parc", "pont", "tour", "château"
    };
    
    private static readonly string[] EnglishWords = new[]
    {
        // Emotions
        "love", "hate", "fear", "joy", "sadness", "happiness", "passion", "hope",
        "anger", "peace", "calm", "anxiety", "terror", "horror", "pleasure", "pain",
        
        // People & Relationships
        "family", "mother", "father", "brother", "sister", "son", "daughter", "friend", "friend",
        "person", "man", "woman", "boy", "girl", "baby", "grandfather", "grandmother",
        
        // Nature
        "sun", "moon", "star", "sky", "earth", "sea", "river", "mountain", "forest",
        "flower", "tree", "water", "fire", "air", "night", "day", "light", "shadow",
        
        // Time
        "time", "hour", "minute", "second", "year", "month", "week", "moment", "eternity",
        "past", "present", "future", "always", "never", "now", "yesterday", "tomorrow",
        
        // Body
        "heart", "soul", "mind", "body", "hand", "eye", "mouth", "head", "foot",
        "blood", "bone", "skin", "hair", "finger", "arm", "leg", "face", "nose",
        
        // Abstract concepts
        "life", "death", "truth", "lie", "freedom", "justice", "reason", "dream",
        "destiny", "luck", "art", "music", "poetry", "beauty", "silence", "voice",
        
        // Colors
        "red", "blue", "green", "yellow", "black", "white", "pink", "orange",
        "violet", "gray", "golden", "silver", "dark", "light", "color",
        
        // Common verbs
        "love", "hate", "live", "die", "think", "feel", "see", "hear",
        "speak", "listen", "walk", "run", "sleep", "dream", "create", "destroy",
        
        // Food & Drink
        "bread", "wine", "water", "milk", "meat", "fruit", "salt", "sugar",
        "coffee", "tea", "cheese", "egg", "fish", "rice", "oil",
        
        // Places
        "house", "city", "country", "world", "street", "square", "church", "school",
        "hospital", "market", "garden", "park", "bridge", "tower", "castle"
    };
    
    // ═══════════════════════════════════════════════════════════════════
    // COGNATE CLUSTER ACCESS (delegated to CognateClusters.cs)
    // ═══════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Access to the centralized cognate clusters for morphing paths.
    /// Delegates to CognateClusters static class for the actual data.
    /// </summary>
    /// <remarks>
    /// The two-layer architecture:
    /// - SemanticFrames.cs: Broad conceptual groups for slot MATCHING (pairing words)
    /// - CognateClusters.cs: Tight linguistic chains for MORPHING (character transitions)
    /// </remarks>
    
    /// <summary>
    /// Finds a cognate cluster containing the given word (case-insensitive).
    /// Delegates to CognateClusters static class.
    /// </summary>
    public static string[]? FindClusterContaining(string word)
        => CognateClusters.FindClusterContaining(word);
    
    /// <summary>
    /// Builds an optimal morphing path between two words through their cognate cluster.
    /// Delegates to CognateClusters static class.
    /// </summary>
    public static string[]? BuildCognatePath(string from, string to)
        => CognateClusters.BuildMorphingPath(from, to);
    
    /// <summary>
    /// Checks if two words can be matched for interpolation using semantic frames.
    /// Words sharing a semantic frame can be paired even if not in the same cognate cluster.
    /// </summary>
    public static bool CanMatch(string word1, string word2)
        => SemanticFrames.ShareFrame(word1, word2) || CognateClusters.AreInSameCluster(word1, word2);
    
    /// <summary>
    /// Gets all words related to the given word through semantic frames.
    /// </summary>
    public static IEnumerable<string> GetRelatedWords(string word)
        => SemanticFrames.GetRelatedWords(word);
}
