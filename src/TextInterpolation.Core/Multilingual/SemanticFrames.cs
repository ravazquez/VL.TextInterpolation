namespace VL.TextInterpolation;

/// <summary>
/// Semantic Frames for slot matching in multilingual interpolation.
/// 
/// Based on FrameNet and WordNet concepts, these frames group words by
/// conceptual domain rather than strict synonymy. Words in the same frame
/// can be paired for interpolation even if they're not direct translations.
/// 
/// For example: "quiero" (I want) and "love" are in the same AFFECTION_EXPRESSION
/// frame because "te quiero" → "I love you" is an idiomatic equivalence,
/// even though "quiero" literally means "want".
/// 
/// <para>
/// The frames are organized hierarchically:
/// - Top-level frames represent broad conceptual domains (EMOTION, TIME, etc.)
/// - Words within a frame share functional/communicative equivalence
/// </para>
/// </summary>
public static class SemanticFrames
{
    // ═══════════════════════════════════════════════════════════════════════════
    // EMOTION FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// AFFECTION_EXPRESSION frame: expressing love, desire, fondness, care.
    /// Includes: love, want (in romantic context), desire, adore, like, cherish.
    /// Key idiomatic mapping: "te quiero" ↔ "I love you"
    /// </summary>
    public static readonly HashSet<string> AffectionExpression = new(StringComparer.OrdinalIgnoreCase)
    {
        // Love (noun/verb)
        "love", "amor", "amore", "amour",
        // Love verb conjugations
        "amo", "amas", "ama", "amamos", "aman",  // Spanish
        "aime", "aimes", "aimons", "aimez", "aiment",  // French
        // Want/desire (in affectionate context - "te quiero")
        "quiero", "quieres", "quiere", "queremos", "quieren",  // Spanish
        "quero", "queres", "quer", "queremos", "querem",  // Portuguese
        "voglio", "vuoi", "vuole", "vogliamo", "vogliono",  // Italian
        "veux", "veut", "voulons", "voulez", "veulent",  // French
        "want", "wants",  // English
        // Like/fondness
        "like", "likes", "gusta", "gustan", "piace", "piacciono",
        // Desire
        "desire", "deseo", "desejo", "desiderio", "désir",
        // Adore
        "adore", "adoro", "adoras", "adora",
        // Care
        "care", "cariño", "carinho"
    };
    
    /// <summary>
    /// POSITIVE_EMOTION frame: joy, happiness, peace, hope.
    /// </summary>
    public static readonly HashSet<string> PositiveEmotion = new(StringComparer.OrdinalIgnoreCase)
    {
        // Joy
        "joy", "alegría", "alegria", "gioia", "joie",
        // Happiness
        "happiness", "felicidad", "felicidade", "felicità", "bonheur", "happy", "feliz",
        // Peace
        "peace", "paz", "pace", "paix", "peaceful", "tranquilo", "tranquila",
        // Hope
        "hope", "esperanza", "esperança", "speranza", "espoir",
        // Calm
        "calm", "calma", "calme"
    };
    
    /// <summary>
    /// NEGATIVE_EMOTION frame: fear, sadness, anger, pain.
    /// </summary>
    public static readonly HashSet<string> NegativeEmotion = new(StringComparer.OrdinalIgnoreCase)
    {
        // Fear
        "fear", "miedo", "medo", "paura", "peur", "afraid", "asustado",
        // Sadness
        "sadness", "tristeza", "tristezza", "tristesse", "sad", "triste",
        // Anger
        "anger", "ira", "rabia", "rabbia", "colère", "angry", "enojado",
        // Pain
        "pain", "dolor", "dor", "dolore", "douleur",
        // Hate
        "hate", "hatred", "odio", "ódio"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // TIME FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// TIME_OF_DAY frame: morning, afternoon, evening, night.
    /// Includes greeting forms: "buenos días" ↔ "good morning"
    /// </summary>
    public static readonly HashSet<string> TimeOfDay = new(StringComparer.OrdinalIgnoreCase)
    {
        // Morning
        "morning", "mañana", "manhã", "mattina", "matin",
        // Day/days (as in "buenos días")
        "day", "days", "día", "días", "dia", "dias", "giorno", "giorni", "jour", "jours",
        // Afternoon
        "afternoon", "tarde", "pomeriggio", "après-midi",
        // Evening
        "evening", "sera", "soir", "soirée",
        // Night
        "night", "noche", "noite", "notte", "nuit",
        // Dawn/dusk
        "dawn", "alba", "alvorada", "aube",
        "dusk", "crepúsculo", "crepuscolo", "crépuscule"
    };
    
    /// <summary>
    /// TEMPORAL_REFERENCE frame: now, then, always, never, etc.
    /// </summary>
    public static readonly HashSet<string> TemporalReference = new(StringComparer.OrdinalIgnoreCase)
    {
        // Now
        "now", "ahora", "agora", "ora", "adesso", "maintenant",
        // Then
        "then", "entonces", "então", "allora", "alors",
        // Always
        "always", "siempre", "sempre", "toujours",
        // Never
        "never", "nunca", "mai", "jamais",
        // Today
        "today", "hoy", "hoje", "oggi", "aujourd'hui",
        // Yesterday
        "yesterday", "ayer", "ontem", "ieri", "hier",
        // Tomorrow
        "tomorrow", "mañana", "amanhã", "domani", "demain"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // PERSON/ADDRESS FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// PERSONAL_PRONOUN_1ST frame: I, me, we, us.
    /// </summary>
    public static readonly HashSet<string> FirstPerson = new(StringComparer.OrdinalIgnoreCase)
    {
        // I
        "I", "yo", "eu", "io", "je",
        // Me
        "me", "mí", "mim", "me", "moi",
        // We
        "we", "nosotros", "nosotras", "nós", "noi", "nous",
        // Us
        "us", "nos"
    };
    
    /// <summary>
    /// PERSONAL_PRONOUN_2ND frame: you (singular and plural, formal and informal).
    /// </summary>
    public static readonly HashSet<string> SecondPerson = new(StringComparer.OrdinalIgnoreCase)
    {
        // You (subject)
        "you", "tú", "tu", "usted", "você", "voi", "vous",
        // You (object)
        "te", "ti", "le", "os", "vous",
        // Your
        "your", "tu", "tus", "su", "sus", "vuestro", "vuestra", "ton", "ta", "tes", "votre", "vos"
    };
    
    /// <summary>
    /// PERSONAL_PRONOUN_3RD frame: he, she, it, they.
    /// </summary>
    public static readonly HashSet<string> ThirdPerson = new(StringComparer.OrdinalIgnoreCase)
    {
        // He
        "he", "él", "ele", "lui", "il",
        // She
        "she", "ella", "ela", "lei", "elle",
        // It
        "it", "ello", "isso", "esso", "ça",
        // They
        "they", "ellos", "ellas", "eles", "elas", "loro", "ils", "elles"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // NATURE FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// CELESTIAL_BODY frame: sun, moon, stars, sky.
    /// </summary>
    public static readonly HashSet<string> CelestialBody = new(StringComparer.OrdinalIgnoreCase)
    {
        // Sun
        "sun", "sol", "sole", "soleil",
        // Moon
        "moon", "luna", "lua", "lune",
        // Star(s)
        "star", "stars", "estrella", "estrellas", "estrela", "estrelas", "stella", "stelle", "étoile", "étoiles",
        // Sky
        "sky", "cielo", "céu", "ciel"
    };
    
    /// <summary>
    /// NATURAL_ELEMENT frame: earth, water, fire, air.
    /// </summary>
    public static readonly HashSet<string> NaturalElement = new(StringComparer.OrdinalIgnoreCase)
    {
        // Earth
        "earth", "tierra", "terra", "terre",
        // Water
        "water", "agua", "água", "acqua", "eau",
        // Fire
        "fire", "fuego", "fogo", "fuoco", "feu",
        // Air
        "air", "aire", "ar", "aria"
    };
    
    /// <summary>
    /// LIGHT_DARKNESS frame: light, shadow, darkness, brightness.
    /// </summary>
    public static readonly HashSet<string> LightDarkness = new(StringComparer.OrdinalIgnoreCase)
    {
        // Light
        "light", "luz", "luce", "lumière",
        // Shadow
        "shadow", "sombra", "ombra", "ombre",
        // Darkness
        "darkness", "dark", "oscuridad", "oscuro", "escuridão", "escuro", "oscurità", "obscurité",
        // Bright
        "bright", "brightness", "brillante", "brilhante", "brillant"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // EXISTENCE/STATE FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// LIFE_DEATH frame: life, death, birth, mortality.
    /// </summary>
    public static readonly HashSet<string> LifeDeath = new(StringComparer.OrdinalIgnoreCase)
    {
        // Life
        "life", "vida", "vita", "vie",
        // Death
        "death", "muerte", "morte", "mort",
        // Birth
        "birth", "nacimiento", "nascimento", "nascita", "naissance",
        // Live/Die verbs
        "live", "vivir", "viver", "vivere", "vivre",
        "die", "morir", "morrer", "morire", "mourir"
    };
    
    /// <summary>
    /// EXISTENCE_STATE frame: being, existence, to be.
    /// </summary>
    public static readonly HashSet<string> ExistenceState = new(StringComparer.OrdinalIgnoreCase)
    {
        // To be (conjugated)
        "am", "is", "are", "be", "being",
        "soy", "eres", "es", "somos", "son",  // Spanish (ser)
        "estoy", "estás", "está", "estamos", "están",  // Spanish (estar)
        "sou", "és", "é", "somos", "são",  // Portuguese (ser)
        "estou", "estás", "está", "estamos", "estão",  // Portuguese (estar)
        "sono", "sei", "è", "siamo", "sono",  // Italian
        "suis", "es", "est", "sommes", "sont"  // French
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // GREETING/SOCIAL FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// GREETING frame: hello, goodbye, welcome.
    /// </summary>
    public static readonly HashSet<string> Greeting = new(StringComparer.OrdinalIgnoreCase)
    {
        // Hello
        "hello", "hi", "hola", "olá", "oi", "ciao", "salut", "bonjour",
        // Goodbye
        "goodbye", "bye", "adiós", "adeus", "tchau", "arrivederci", "au revoir",
        // Welcome
        "welcome", "bienvenido", "bienvenida", "bem-vindo", "benvenuto", "bienvenu",
        // Good (as in greetings)
        "good", "buen", "bueno", "buenos", "buenas", "bom", "boa", "bons", "boas", "buon", "buono", "buona", "bon", "bonne"
    };
    
    /// <summary>
    /// GRATITUDE frame: thank you, please, you're welcome.
    /// </summary>
    public static readonly HashSet<string> Gratitude = new(StringComparer.OrdinalIgnoreCase)
    {
        // Thank you
        "thanks", "thank", "gracias", "obrigado", "obrigada", "grazie", "merci",
        // Please
        "please", "por", "favor", "per", "favore", "s'il", "plaît",
        // You're welcome
        "welcome", "nada", "prego", "rien"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // BODY/HEART FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// HEART_SOUL frame: heart, soul, spirit (often used metaphorically).
    /// </summary>
    public static readonly HashSet<string> HeartSoul = new(StringComparer.OrdinalIgnoreCase)
    {
        // Heart
        "heart", "corazón", "coração", "cuore", "cœur",
        // Soul
        "soul", "alma", "anima", "âme",
        // Spirit
        "spirit", "espíritu", "espírito", "spirito", "esprit"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // QUALITY FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// BEAUTY frame: beautiful, pretty, lovely.
    /// </summary>
    public static readonly HashSet<string> Beauty = new(StringComparer.OrdinalIgnoreCase)
    {
        // Beautiful
        "beautiful", "hermoso", "hermosa", "belo", "bela", "bello", "bella", "beau", "belle",
        // Pretty
        "pretty", "bonito", "bonita", "lindo", "linda", "joli", "jolie",
        // Beauty (noun)
        "beauty", "belleza", "beleza", "bellezza", "beauté"
    };
    
    /// <summary>
    /// TRUTH frame: truth, true, real.
    /// </summary>
    public static readonly HashSet<string> Truth = new(StringComparer.OrdinalIgnoreCase)
    {
        // Truth
        "truth", "verdad", "verdade", "verità", "vérité", "Wahrheit",
        // True
        "true", "verdadero", "verdadeira", "vero", "vera", "vrai", "vraie", "wahr",
        // Real
        "real", "real", "reale", "réel", "réelle"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // SIZE/DIMENSION FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// SIZE frame: big, small, large, tiny.
    /// </summary>
    public static readonly HashSet<string> Size = new(StringComparer.OrdinalIgnoreCase)
    {
        // Big/Large
        "big", "large", "grande", "grande", "grand", "groß",
        // Small
        "small", "pequeño", "pequeno", "piccolo", "petit", "klein",
        // Long/Short
        "long", "largo", "longo", "lungo", "long", "lang",
        "short", "corto", "curto", "court", "kurz"
    };
    
    /// <summary>
    /// TEMPERATURE frame: hot, cold, warm, cool.
    /// </summary>
    public static readonly HashSet<string> Temperature = new(StringComparer.OrdinalIgnoreCase)
    {
        // Hot/Warm
        "hot", "warm", "caliente", "quente", "caldo", "chaud", "heiß",
        // Cold/Cool
        "cold", "cool", "frío", "frio", "freddo", "froid", "kalt"
    };
    
    /// <summary>
    /// SPEED frame: fast, slow, quick.
    /// </summary>
    public static readonly HashSet<string> Speed = new(StringComparer.OrdinalIgnoreCase)
    {
        // Fast/Quick
        "fast", "quick", "rápido", "rapido", "rapide", "schnell",
        // Slow
        "slow", "lento", "lent", "langsam"
    };
    
    /// <summary>
    /// AGE frame: old, new, young.
    /// </summary>
    public static readonly HashSet<string> Age = new(StringComparer.OrdinalIgnoreCase)
    {
        // Old
        "old", "viejo", "velho", "vecchio", "vieux", "alt",
        // New
        "new", "nuevo", "novo", "nuovo", "nouveau", "neu",
        // Young
        "young", "joven", "jovem", "giovane", "jeune", "jung"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // QUESTION FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// QUESTION_WORDS frame: what, who, where, when, why, how.
    /// </summary>
    public static readonly HashSet<string> QuestionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // What
        "what", "qué", "que", "che", "quoi", "was",
        // Who
        "who", "quién", "quem", "chi", "qui", "wer",
        // Where
        "where", "dónde", "onde", "dove", "où", "wo",
        // When
        "when", "cuándo", "quando", "quand", "wann",
        // Why
        "why", "porqué", "perché", "pourquoi", "warum",
        // How
        "how", "cómo", "como", "come", "comment", "wie"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // NUMBER FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// NUMBERS frame: one, two, three, etc.
    /// </summary>
    public static readonly HashSet<string> Numbers = new(StringComparer.OrdinalIgnoreCase)
    {
        // One
        "one", "uno", "um", "un", "eins",
        // Two
        "two", "dos", "dois", "due", "deux", "zwei",
        // Three
        "three", "tres", "três", "tre", "trois", "drei",
        // Four
        "four", "cuatro", "quatro", "quattro", "quatre", "vier",
        // Five
        "five", "cinco", "cinque", "cinq", "fünf"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // BODY FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// BODY_PARTS frame: head, hand, eye, body.
    /// </summary>
    public static readonly HashSet<string> BodyParts = new(StringComparer.OrdinalIgnoreCase)
    {
        // Eye
        "eye", "eyes", "ojo", "ojos", "olho", "olhos", "occhio", "occhi", "œil", "yeux", "Auge", "Augen",
        // Hand
        "hand", "hands", "mano", "manos", "mão", "mãos", "main", "mains", "Hand", "Hände",
        // Head
        "head", "cabeza", "cabeça", "testa", "tête", "Kopf",
        // Body
        "body", "cuerpo", "corpo", "corps", "Körper",
        // Blood
        "blood", "sangre", "sangue", "sang", "Blut"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // FAMILY FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// FAMILY frame: mother, father, brother, sister, family.
    /// </summary>
    public static readonly HashSet<string> Family = new(StringComparer.OrdinalIgnoreCase)
    {
        // Mother
        "mother", "mom", "madre", "mãe", "mamma", "mère", "Mutter",
        // Father
        "father", "dad", "padre", "pai", "papà", "père", "Vater",
        // Brother
        "brother", "hermano", "irmão", "fratello", "frère", "Bruder",
        // Sister
        "sister", "hermana", "irmã", "sorella", "sœur", "Schwester",
        // Family
        "family", "familia", "família", "famiglia", "famille", "Familie"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // COGNITIVE FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// COGNITION frame: think, believe, know, understand.
    /// </summary>
    public static readonly HashSet<string> Cognition = new(StringComparer.OrdinalIgnoreCase)
    {
        // Think
        "think", "pensar", "pensare", "penser", "denken",
        // Believe
        "believe", "creer", "credere", "croire", "glauben",
        // Know
        "know", "saber", "conocer", "sapere", "conoscere", "savoir", "connaître", "wissen", "kennen",
        // Understand
        "understand", "entender", "comprender", "capire", "comprendre", "verstehen"
    };
    
    /// <summary>
    /// COMMUNICATION frame: speak, talk, say, listen.
    /// </summary>
    public static readonly HashSet<string> Communication = new(StringComparer.OrdinalIgnoreCase)
    {
        // Speak/Talk
        "speak", "talk", "hablar", "falar", "parlare", "parler", "sprechen",
        // Say
        "say", "decir", "dizer", "dire", "sagen",
        // Listen/Hear
        "listen", "hear", "escuchar", "escutar", "ouvir", "ascoltare", "écouter", "hören"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // LOCATION/PLACE FRAMES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// LOCATION frame: here, there, where.
    /// </summary>
    public static readonly HashSet<string> Location = new(StringComparer.OrdinalIgnoreCase)
    {
        // Here
        "here", "aquí", "aqui", "qui", "ici", "hier",
        // There
        "there", "allí", "ali", "lì", "là", "dort"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // ARTICLES & DETERMINERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// DEFINITE_ARTICLE frame: the, el, la, le, etc.
    /// </summary>
    public static readonly HashSet<string> DefiniteArticle = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "el", "la", "los", "las", "o", "a", "os", "as", "il", "lo", "la", "i", "gli", "le", "le", "la", "les", "der", "die", "das"
    };
    
    /// <summary>
    /// POSSESSIVE frame: my, your, his, her, our, their.
    /// </summary>
    public static readonly HashSet<string> Possessive = new(StringComparer.OrdinalIgnoreCase)
    {
        // My
        "my", "mi", "mis", "meu", "minha", "mio", "mia", "mon", "ma", "mes", "mein", "meine",
        // Your
        "your", "tu", "tus", "seu", "sua", "tuo", "tua", "ton", "ta", "tes", "dein", "deine",
        // His/Her/Its
        "his", "her", "its", "su", "sus", "seu", "sua", "suo", "sua", "son", "sa", "ses", "sein", "seine", "ihr", "ihre",
        // Our
        "our", "nuestro", "nuestra", "nosso", "nossa", "nostro", "nostra", "notre", "nos", "unser", "unsere",
        // Their
        "their", "su", "sus", "seu", "sua", "loro", "leur", "leurs", "ihr", "ihre"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // NEGATION FRAME
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// NEGATION frame: no, not, never, nothing.
    /// </summary>
    public static readonly HashSet<string> Negation = new(StringComparer.OrdinalIgnoreCase)
    {
        // No/Not
        "no", "not", "non", "não", "nicht", "ne", "pas",
        // Never
        "never", "nunca", "mai", "jamais", "nie", "niemals",
        // Nothing
        "nothing", "nada", "niente", "rien", "nichts"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // IDENTITY/SAMENESS FRAME
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// IDENTITY frame: same, different, equal, like.
    /// </summary>
    public static readonly HashSet<string> Identity = new(StringComparer.OrdinalIgnoreCase)
    {
        // Same
        "same", "mismo", "misma", "mesmo", "mesma", "stesso", "stessa", "même", "gleich",
        // Different
        "different", "diferente", "diverso", "différent", "anders", "verschieden",
        // Other
        "other", "otro", "otra", "outro", "outra", "altro", "altra", "autre", "andere"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // STATE CHANGE FRAME
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// STATE_CHANGE frame: become, return, change, stay.
    /// </summary>
    public static readonly HashSet<string> StateChange = new(StringComparer.OrdinalIgnoreCase)
    {
        // Be/Become
        "be", "become", "ser", "estar", "essere", "être", "sein", "werden",
        // Return
        "return", "volver", "voltar", "tornare", "retourner", "zurückkehren",
        // Was/Were
        "was", "were", "fue", "era", "foi", "fu", "era", "fut", "était", "war"
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // LOOKUP METHODS
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// All frames indexed for quick lookup.
    /// </summary>
    private static readonly (string Name, HashSet<string> Words)[] AllFrames = new[]
    {
        // Emotion frames
        ("AffectionExpression", AffectionExpression),
        ("PositiveEmotion", PositiveEmotion),
        ("NegativeEmotion", NegativeEmotion),
        
        // Time frames
        ("TimeOfDay", TimeOfDay),
        ("TemporalReference", TemporalReference),
        
        // Person frames
        ("FirstPerson", FirstPerson),
        ("SecondPerson", SecondPerson),
        ("ThirdPerson", ThirdPerson),
        
        // Nature frames
        ("CelestialBody", CelestialBody),
        ("NaturalElement", NaturalElement),
        ("LightDarkness", LightDarkness),
        
        // Existence frames
        ("LifeDeath", LifeDeath),
        ("ExistenceState", ExistenceState),
        
        // Social frames
        ("Greeting", Greeting),
        ("Gratitude", Gratitude),
        
        // Body/metaphor frames
        ("HeartSoul", HeartSoul),
        
        // Quality frames
        ("Beauty", Beauty),
        ("Truth", Truth),
        
        // Size/Dimension frames
        ("Size", Size),
        ("Temperature", Temperature),
        ("Speed", Speed),
        ("Age", Age),
        
        // Question frames
        ("QuestionWords", QuestionWords),
        
        // Number frames
        ("Numbers", Numbers),
        
        // Body frames
        ("BodyParts", BodyParts),
        
        // Family frames
        ("Family", Family),
        
        // Cognitive frames
        ("Cognition", Cognition),
        ("Communication", Communication),
        
        // Location frames
        ("Location", Location),
        
        // Article/Determiner frames
        ("DefiniteArticle", DefiniteArticle),
        ("Possessive", Possessive),
        
        // Negation frame
        ("Negation", Negation),
        
        // Identity frame
        ("Identity", Identity),
        
        // State change frame
        ("StateChange", StateChange)
    };
    
    /// <summary>
    /// Finds all frames containing the given word.
    /// A word can belong to multiple frames.
    /// </summary>
    public static IEnumerable<string> FindFramesContaining(string word)
    {
        if (string.IsNullOrEmpty(word)) yield break;
        
        foreach (var (name, words) in AllFrames)
        {
            if (words.Contains(word))
                yield return name;
        }
    }
    
    /// <summary>
    /// Checks if two words share at least one semantic frame.
    /// This is used for slot matching - words that share a frame
    /// can be paired for interpolation.
    /// </summary>
    public static bool ShareFrame(string word1, string word2)
    {
        if (string.IsNullOrEmpty(word1) || string.IsNullOrEmpty(word2))
            return false;
        
        foreach (var (_, words) in AllFrames)
        {
            if (words.Contains(word1) && words.Contains(word2))
                return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// Gets all words in the same frame(s) as the given word.
    /// </summary>
    public static IEnumerable<string> GetRelatedWords(string word)
    {
        if (string.IsNullOrEmpty(word)) yield break;
        
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var (_, words) in AllFrames)
        {
            if (words.Contains(word))
            {
                foreach (var w in words)
                {
                    if (seen.Add(w))
                        yield return w;
                }
            }
        }
    }
}
