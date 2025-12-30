namespace VL.TextInterpolation;

/// <summary>
/// Cognate Clusters for morphing paths in multilingual interpolation.
/// 
/// Unlike SemanticFrames (which group by conceptual meaning), CognateClusters
/// define the actual linguistic paths for character-by-character morphing.
/// Each cluster is an ordered sequence showing how a word transforms
/// through related forms across languages.
/// 
/// Language order in clusters: ES (Spanish) → PT (Portuguese) → IT (Italian) → FR (French) → DE (German) → EN (English)
/// 
/// For example:
/// - "quiero" morphs through: quiero → quero → voglio → veux → will → want
/// - "amor" morphs through: amor → amore → amour → Liebe → love
/// 
/// <para>
/// The paths are designed for smooth orthographic transitions:
/// - Adjacent words in a path should be visually similar
/// - Paths go through cognates (words with shared etymology)
/// - Duplicates in paths create "dwell time" on certain forms
/// </para>
/// </summary>
public static class CognateClusters
{
    // ═══════════════════════════════════════════════════════════════════════════
    // SUPPORTED LANGUAGES
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>All supported language codes in order of progression.</summary>
    public static readonly string[] SupportedLanguages = { "es", "pt", "it", "fr", "de", "en" };
    
    /// <summary>
    /// Maps words to their language code.
    /// This enables filtering paths to only use certain languages.
    /// </summary>
    public static IReadOnlyDictionary<string, string> WordLanguages => _wordLanguages.Value;
    
    private static readonly Lazy<Dictionary<string, string>> _wordLanguages = new(BuildWordLanguageIndex);
    
    // ═══════════════════════════════════════════════════════════════════════════
    // NATURE CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Nature
    
    /// <summary>Sun: sol → soleil → sole → sun</summary>
    public static readonly string[] Sun = { "sol", "sol", "sole", "soleil", "soleil", "sun", "sun" };
    
    /// <summary>Moon: luna → lua → lune → moon</summary>
    public static readonly string[] Moon = { "luna", "luna", "lua", "lune", "lune", "moon", "moon" };
    
    /// <summary>Star: estrella → estrela → stella → étoile → star</summary>
    public static readonly string[] Star = { "estrella", "estrella", "estrela", "stella", "stella", "étoile", "étoile", "star", "star" };
    
    /// <summary>Water: agua → água → acqua → eau → water</summary>
    public static readonly string[] Water = { "agua", "agua", "água", "acqua", "acqua", "eau", "eau", "water", "water" };
    
    /// <summary>Fire: fuego → fogo → fuoco → feu → fire</summary>
    public static readonly string[] Fire = { "fuego", "fuego", "fogo", "fuoco", "fuoco", "feu", "feu", "fire", "fire" };
    
    /// <summary>Earth: tierra → terra → terre → earth</summary>
    public static readonly string[] Earth = { "tierra", "tierra", "terra", "terra", "terre", "terre", "earth", "earth" };
    
    /// <summary>Sky: cielo → céu → ciel → sky</summary>
    public static readonly string[] Sky = { "cielo", "cielo", "céu", "ciel", "ciel", "sky", "sky" };
    
    /// <summary>Sea: mar → mare → mer → sea</summary>
    public static readonly string[] Sea = { "mar", "mar", "mare", "mare", "mer", "mer", "sea", "sea" };
    
    /// <summary>Night: noche → noite → notte → nuit → night</summary>
    public static readonly string[] Night = { "noche", "noche", "noite", "notte", "notte", "nuit", "nuit", "night", "night" };
    
    /// <summary>Day: día → dia → giorno → jour → day</summary>
    public static readonly string[] Day = { "día", "día", "dia", "giorno", "giorno", "jour", "jour", "day", "day" };
    
    /// <summary>Light: luz → luce → lumière → light</summary>
    public static readonly string[] Light = { "luz", "luz", "luce", "luce", "lumière", "lumière", "light", "light" };
    
    /// <summary>Shadow: sombra → ombra → ombre → shadow</summary>
    public static readonly string[] Shadow = { "sombra", "sombra", "ombra", "ombre", "ombre", "shadow", "shadow" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // EMOTION CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Emotions
    
    /// <summary>Love (noun): amor → amore → amour → love</summary>
    public static readonly string[] Love = { "amor", "amor", "amore", "amore", "amour", "amour", "love", "love" };
    
    /// <summary>Love (verb - I love): amo → aime → love</summary>
    public static readonly string[] LoveVerb = { "amo", "amo", "amo", "aime", "aime", "love", "love" };
    
    /// <summary>Want (I want): quiero → quero → voglio → veux → want</summary>
    public static readonly string[] Want = { "quiero", "quiero", "quero", "quero", "voglio", "voglio", "veux", "veux", "want", "want" };
    
    /// <summary>Heart: corazón → coração → cuore → cœur → heart</summary>
    public static readonly string[] Heart = { "corazón", "corazón", "coração", "coração", "cuore", "cuore", "cœur", "cœur", "heart", "heart" };
    
    /// <summary>Life: vida → vita → vie → life</summary>
    public static readonly string[] Life = { "vida", "vida", "vita", "vita", "vie", "vie", "life", "life" };
    
    /// <summary>Death: muerte → morte → mort → death</summary>
    public static readonly string[] Death = { "muerte", "muerte", "morte", "morte", "mort", "mort", "death", "death" };
    
    /// <summary>Fear: miedo → medo → paura → peur → fear</summary>
    public static readonly string[] Fear = { "miedo", "miedo", "medo", "paura", "paura", "peur", "peur", "fear", "fear" };
    
    /// <summary>Joy: alegría → alegria → gioia → joie → joy</summary>
    public static readonly string[] Joy = { "alegría", "alegría", "alegria", "gioia", "gioia", "joie", "joie", "joy", "joy" };
    
    /// <summary>Peace: paz → pace → paix → peace</summary>
    public static readonly string[] Peace = { "paz", "paz", "pace", "pace", "paix", "paix", "peace", "peace" };
    
    /// <summary>Pain: dolor → dor → dolore → douleur → pain</summary>
    public static readonly string[] Pain = { "dolor", "dolor", "dor", "dolore", "dolore", "douleur", "douleur", "pain", "pain" };
    
    /// <summary>Soul: alma → anima → âme → soul</summary>
    public static readonly string[] Soul = { "alma", "alma", "anima", "anima", "âme", "âme", "soul", "soul" };
    
    /// <summary>Hope: esperanza → esperança → speranza → espoir → hope</summary>
    public static readonly string[] Hope = { "esperanza", "esperanza", "esperança", "speranza", "speranza", "espoir", "espoir", "hope", "hope" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // PRONOUN CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Pronouns
    
    /// <summary>I: yo → eu → io → je → I</summary>
    public static readonly string[] I = { "yo", "yo", "eu", "io", "io", "je", "je", "I", "I" };
    
    /// <summary>You (informal subject): tú → tu → you</summary>
    public static readonly string[] YouSubject = { "tú", "tú", "tu", "tu", "you", "you" };
    
    /// <summary>You (object): te → ti → you</summary>
    public static readonly string[] YouObject = { "te", "te", "ti", "ti", "te", "you", "you" };
    
    /// <summary>He: él → ele → lui → il → he</summary>
    public static readonly string[] He = { "él", "él", "ele", "lui", "lui", "il", "il", "he", "he" };
    
    /// <summary>She: ella → ela → lei → elle → she</summary>
    public static readonly string[] She = { "ella", "ella", "ela", "lei", "lei", "elle", "elle", "she", "she" };
    
    /// <summary>We: nosotros → nós → noi → nous → we</summary>
    public static readonly string[] We = { "nosotros", "nosotros", "nós", "noi", "noi", "nous", "nous", "we", "we" };
    
    /// <summary>They: ellos → eles → loro → ils → they</summary>
    public static readonly string[] They = { "ellos", "ellos", "eles", "loro", "loro", "ils", "ils", "they", "they" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // VERB CLUSTERS (Conjugated Forms)
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Verbs
    
    /// <summary>To be (I am): soy → sou → sono → suis → am</summary>
    public static readonly string[] Am = { "soy", "soy", "sou", "sono", "sono", "suis", "suis", "am", "am" };
    
    /// <summary>To be (I am - estar): estoy → estou → am</summary>
    public static readonly string[] AmEstar = { "estoy", "estoy", "estou", "estou", "am", "am" };
    
    /// <summary>To have (I have): tengo → tenho → ho → ai → have</summary>
    public static readonly string[] Have = { "tengo", "tengo", "tenho", "ho", "ho", "ai", "ai", "have", "have" };
    
    /// <summary>To go (I go): voy → vou → vado → vais → go</summary>
    public static readonly string[] Go = { "voy", "voy", "vou", "vado", "vado", "vais", "vais", "go", "go" };
    
    /// <summary>To know: sé → sei → so → sais → know</summary>
    public static readonly string[] Know = { "sé", "sé", "sei", "so", "so", "sais", "sais", "know", "know" };
    
    /// <summary>To see (I see): veo → vejo → vedo → vois → see</summary>
    public static readonly string[] See = { "veo", "veo", "vejo", "vedo", "vedo", "vois", "vois", "see", "see" };
    
    /// <summary>To do/make (I do): hago → faço → faccio → fais → do/make</summary>
    public static readonly string[] Do = { "hago", "hago", "faço", "faccio", "faccio", "fais", "fais", "do", "make" };
    
    /// <summary>To say (I say): digo → digo → dico → dis → say</summary>
    public static readonly string[] Say = { "digo", "digo", "digo", "dico", "dico", "dis", "dis", "say", "say" };
    
    /// <summary>To come (I come): vengo → venho → vengo → viens → come</summary>
    public static readonly string[] Come = { "vengo", "vengo", "venho", "vengo", "viens", "viens", "come", "come" };
    
    /// <summary>To give (I give): doy → dou → do → donne → give</summary>
    public static readonly string[] Give = { "doy", "doy", "dou", "do", "donne", "donne", "give", "give" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // GREETING CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Greetings
    
    /// <summary>Good: bueno/buen → bom → buono → bon → good</summary>
    public static readonly string[] Good = { "bueno", "buen", "buenos", "bom", "bom", "buono", "buon", "bon", "bon", "good", "good" };
    
    /// <summary>Morning: mañana → manhã → mattina → matin → morning</summary>
    public static readonly string[] Morning = { "mañana", "mañana", "manhã", "mattina", "mattina", "matin", "matin", "morning", "morning" };
    
    /// <summary>Thanks: gracias → obrigado → grazie → merci → thanks</summary>
    public static readonly string[] Thanks = { "gracias", "gracias", "obrigado", "grazie", "grazie", "merci", "merci", "thanks", "thanks" };
    
    /// <summary>Hello: hola → olá → ciao → salut → hello</summary>
    public static readonly string[] Hello = { "hola", "hola", "olá", "ciao", "ciao", "salut", "salut", "hello", "hello" };
    
    /// <summary>Goodbye: adiós → adeus → arrivederci → au revoir → goodbye</summary>
    public static readonly string[] Goodbye = { "adiós", "adiós", "adeus", "arrivederci", "arrivederci", "revoir", "goodbye", "goodbye" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // PREPOSITION/CONJUNCTION CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Prepositions
    
    /// <summary>And: y → e → et → and</summary>
    public static readonly string[] And = { "y", "y", "e", "e", "et", "et", "and", "and" };
    
    /// <summary>Or: o → ou → or</summary>
    public static readonly string[] Or = { "o", "o", "ou", "ou", "or", "or" };
    
    /// <summary>With: con → com → avec → with</summary>
    public static readonly string[] With = { "con", "con", "com", "avec", "avec", "with", "with" };
    
    /// <summary>Without: sin → sem → senza → sans → without</summary>
    public static readonly string[] Without = { "sin", "sin", "sem", "senza", "senza", "sans", "sans", "without", "without" };
    
    /// <summary>For: para → per → pour → for</summary>
    public static readonly string[] For = { "para", "para", "per", "per", "pour", "pour", "for", "for" };
    
    /// <summary>In: en → em → in → dans → in</summary>
    public static readonly string[] In = { "en", "en", "em", "in", "in", "dans", "in" };
    
    /// <summary>Of: de → di → of</summary>
    public static readonly string[] Of = { "de", "de", "di", "di", "of", "of" };
    
    /// <summary>To: a → à → to</summary>
    public static readonly string[] To = { "a", "a", "à", "à", "to", "to" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // QUALITY CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Qualities
    
    /// <summary>Beautiful: hermoso → belo → bello → beau → beautiful</summary>
    public static readonly string[] Beautiful = { "hermoso", "hermoso", "belo", "bello", "bello", "beau", "beau", "beautiful", "beautiful" };
    
    /// <summary>Dark: oscuro → escuro → scuro → sombre → dark</summary>
    public static readonly string[] Dark = { "oscuro", "oscuro", "escuro", "scuro", "scuro", "sombre", "sombre", "dark", "dark" };
    
    /// <summary>Truth: verdad → verdade → verità → vérité → truth</summary>
    public static readonly string[] Truth = { "verdad", "verdad", "verdade", "verità", "verità", "vérité", "vérité", "truth", "truth" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // FAMILY CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Family
    
    /// <summary>Mother: madre → mãe → madre → mère → mother</summary>
    public static readonly string[] Mother = { "madre", "madre", "mãe", "madre", "mère", "mère", "mother", "mother" };
    
    /// <summary>Father: padre → pai → padre → père → father</summary>
    public static readonly string[] Father = { "padre", "padre", "pai", "padre", "père", "père", "father", "father" };
    
    /// <summary>Brother: hermano → irmão → fratello → frère → brother</summary>
    public static readonly string[] Brother = { "hermano", "hermano", "irmão", "fratello", "fratello", "frère", "frère", "brother", "brother" };
    
    /// <summary>Sister: hermana → irmã → sorella → sœur → sister</summary>
    public static readonly string[] Sister = { "hermana", "hermana", "irmã", "sorella", "sorella", "sœur", "sœur", "sister", "sister" };
    
    /// <summary>Family: familia → família → famiglia → famille → family</summary>
    public static readonly string[] Family = { "familia", "familia", "família", "famiglia", "famiglia", "famille", "famille", "family", "family" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // TIME & TEMPORAL CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Time
    
    /// <summary>Time: tiempo → tempo → temps → Zeit → time</summary>
    public static readonly string[] Time = { "tiempo", "tiempo", "tempo", "tempo", "temps", "temps", "Zeit", "time", "time" };
    
    /// <summary>Hour: hora → ora → heure → Stunde → hour</summary>
    public static readonly string[] Hour = { "hora", "hora", "ora", "ora", "heure", "heure", "Stunde", "hour", "hour" };
    
    /// <summary>Year: año → ano → anno → an → Jahr → year</summary>
    public static readonly string[] Year = { "año", "año", "ano", "anno", "anno", "an", "an", "Jahr", "year", "year" };
    
    /// <summary>Today: hoy → hoje → oggi → aujourd'hui → heute → today</summary>
    public static readonly string[] Today = { "hoy", "hoy", "hoje", "oggi", "oggi", "aujourd'hui", "heute", "today", "today" };
    
    /// <summary>Tomorrow: mañana → amanhã → domani → demain → morgen → tomorrow</summary>
    public static readonly string[] Tomorrow = { "mañana", "amanhã", "domani", "domani", "demain", "demain", "morgen", "tomorrow", "tomorrow" };
    
    /// <summary>Yesterday: ayer → ontem → ieri → hier → gestern → yesterday</summary>
    public static readonly string[] Yesterday = { "ayer", "ayer", "ontem", "ieri", "ieri", "hier", "gestern", "yesterday", "yesterday" };
    
    /// <summary>Always: siempre → sempre → toujours → immer → always</summary>
    public static readonly string[] Always = { "siempre", "siempre", "sempre", "sempre", "toujours", "toujours", "immer", "always", "always" };
    
    /// <summary>Never: nunca → mai → jamais → nie → never</summary>
    public static readonly string[] Never = { "nunca", "nunca", "mai", "mai", "jamais", "jamais", "nie", "never", "never" };
    
    /// <summary>Now: ahora → agora → ora → maintenant → jetzt → now</summary>
    public static readonly string[] Now = { "ahora", "ahora", "agora", "ora", "ora", "maintenant", "jetzt", "now", "now" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // ADJECTIVE CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Adjectives
    
    /// <summary>Big/Large: grande → grande → grand → groß → big/large</summary>
    public static readonly string[] Big = { "grande", "grande", "grande", "grande", "grand", "grand", "groß", "big", "large" };
    
    /// <summary>Small: pequeño → pequeno → piccolo → petit → klein → small</summary>
    public static readonly string[] Small = { "pequeño", "pequeño", "pequeno", "piccolo", "piccolo", "petit", "petit", "klein", "small", "small" };
    
    /// <summary>New: nuevo → novo → nuovo → nouveau → neu → new</summary>
    public static readonly string[] New = { "nuevo", "nuevo", "novo", "nuovo", "nuovo", "nouveau", "nouveau", "neu", "new", "new" };
    
    /// <summary>Old: viejo → velho → vecchio → vieux → alt → old</summary>
    public static readonly string[] Old = { "viejo", "viejo", "velho", "vecchio", "vecchio", "vieux", "vieux", "alt", "old", "old" };
    
    /// <summary>Young: joven → jovem → giovane → jeune → jung → young</summary>
    public static readonly string[] Young = { "joven", "joven", "jovem", "giovane", "giovane", "jeune", "jeune", "jung", "young", "young" };
    
    /// <summary>Hot/Warm: caliente → quente → caldo → chaud → heiß → hot</summary>
    public static readonly string[] Hot = { "caliente", "caliente", "quente", "caldo", "caldo", "chaud", "chaud", "heiß", "hot", "warm" };
    
    /// <summary>Cold: frío → frio → freddo → froid → kalt → cold</summary>
    public static readonly string[] Cold = { "frío", "frío", "frio", "freddo", "freddo", "froid", "froid", "kalt", "cold", "cold" };
    
    /// <summary>Long: largo → longo → lungo → long → lang → long</summary>
    public static readonly string[] Long = { "largo", "largo", "longo", "lungo", "lungo", "long", "long", "lang", "long" };
    
    /// <summary>Short: corto → curto → corto → court → kurz → short</summary>
    public static readonly string[] Short = { "corto", "corto", "curto", "corto", "court", "court", "kurz", "short", "short" };
    
    /// <summary>Fast: rápido → rápido → rapido → rapide → schnell → fast</summary>
    public static readonly string[] Fast = { "rápido", "rápido", "rapido", "rapido", "rapide", "rapide", "schnell", "fast", "fast" };
    
    /// <summary>Slow: lento → lento → lent → langsam → slow</summary>
    public static readonly string[] Slow = { "lento", "lento", "lento", "lent", "lent", "langsam", "slow", "slow" };
    
    /// <summary>Strong: fuerte → forte → fort → stark → strong</summary>
    public static readonly string[] Strong = { "fuerte", "fuerte", "forte", "forte", "fort", "fort", "stark", "strong", "strong" };
    
    /// <summary>Sweet: dulce → doce → dolce → doux → süß → sweet</summary>
    public static readonly string[] Sweet = { "dulce", "dulce", "doce", "dolce", "dolce", "doux", "doux", "süß", "sweet", "sweet" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // ADVERB CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Adverbs
    
    /// <summary>Here: aquí → aqui → qui → ici → hier → here</summary>
    public static readonly string[] Here = { "aquí", "aquí", "aqui", "qui", "qui", "ici", "ici", "hier", "here", "here" };
    
    /// <summary>There: allí → ali → lì → là → dort → there</summary>
    public static readonly string[] There = { "allí", "allí", "ali", "lì", "là", "là", "dort", "there", "there" };
    
    /// <summary>Very: muy → muito → molto → très → sehr → very</summary>
    public static readonly string[] Very = { "muy", "muy", "muito", "molto", "molto", "très", "très", "sehr", "very", "very" };
    
    /// <summary>Well: bien → bem → bene → bien → gut → well</summary>
    public static readonly string[] Well = { "bien", "bien", "bem", "bene", "bene", "bien", "gut", "well", "well" };
    
    /// <summary>Also/Too: también → também → anche → aussi → auch → also</summary>
    public static readonly string[] Also = { "también", "también", "também", "anche", "anche", "aussi", "aussi", "auch", "also", "too" };
    
    /// <summary>Only: solo → só → solo → seulement → nur → only</summary>
    public static readonly string[] Only = { "solo", "solo", "só", "solo", "seulement", "seulement", "nur", "only", "only" };
    
    /// <summary>Still/Yet: todavía → ainda → ancora → encore → noch → still</summary>
    public static readonly string[] Still = { "todavía", "todavía", "ainda", "ancora", "ancora", "encore", "encore", "noch", "still", "yet" };
    
    /// <summary>Already: ya → já → già → déjà → schon → already</summary>
    public static readonly string[] Already = { "ya", "ya", "já", "già", "già", "déjà", "déjà", "schon", "already", "already" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // MORE VERB CLUSTERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region MoreVerbs
    
    /// <summary>Think: pensar → pensar → pensare → penser → denken → think</summary>
    public static readonly string[] Think = { "pensar", "pensar", "pensare", "pensare", "penser", "penser", "denken", "think", "think" };
    
    /// <summary>Speak/Talk: hablar → falar → parlare → parler → sprechen → speak</summary>
    public static readonly string[] Speak = { "hablar", "hablar", "falar", "parlare", "parlare", "parler", "parler", "sprechen", "speak", "talk" };
    
    /// <summary>Listen/Hear: escuchar → escutar → ascoltare → écouter → hören → listen</summary>
    public static readonly string[] Listen = { "escuchar", "escuchar", "escutar", "ascoltare", "ascoltare", "écouter", "écouter", "hören", "listen", "hear" };
    
    /// <summary>Eat: comer → mangiare → manger → essen → eat</summary>
    public static readonly string[] Eat = { "comer", "comer", "mangiare", "mangiare", "manger", "manger", "essen", "eat", "eat" };
    
    /// <summary>Drink: beber → bere → boire → trinken → drink</summary>
    public static readonly string[] Drink = { "beber", "beber", "bere", "bere", "boire", "boire", "trinken", "drink", "drink" };
    
    /// <summary>Sleep: dormir → dormire → dormir → schlafen → sleep</summary>
    public static readonly string[] Sleep = { "dormir", "dormir", "dormire", "dormire", "dormir", "dormir", "schlafen", "sleep", "sleep" };
    
    /// <summary>Dream: soñar → sonhar → sognare → rêver → träumen → dream</summary>
    public static readonly string[] Dream = { "soñar", "soñar", "sonhar", "sognare", "sognare", "rêver", "rêver", "träumen", "dream", "dream" };
    
    /// <summary>Live: vivir → viver → vivere → vivre → leben → live</summary>
    public static readonly string[] Live = { "vivir", "vivir", "viver", "vivere", "vivere", "vivre", "vivre", "leben", "live", "live" };
    
    /// <summary>Die: morir → morrer → morire → mourir → sterben → die</summary>
    public static readonly string[] Die = { "morir", "morir", "morrer", "morire", "morire", "mourir", "mourir", "sterben", "die", "die" };
    
    /// <summary>Work: trabajar → trabalhar → lavorare → travailler → arbeiten → work</summary>
    public static readonly string[] Work = { "trabajar", "trabajar", "trabalhar", "lavorare", "lavorare", "travailler", "travailler", "arbeiten", "work", "work" };
    
    /// <summary>Read: leer → ler → leggere → lire → lesen → read</summary>
    public static readonly string[] Read = { "leer", "leer", "ler", "leggere", "leggere", "lire", "lire", "lesen", "read", "read" };
    
    /// <summary>Write: escribir → escrever → scrivere → écrire → schreiben → write</summary>
    public static readonly string[] Write = { "escribir", "escribir", "escrever", "scrivere", "scrivere", "écrire", "écrire", "schreiben", "write", "write" };
    
    /// <summary>Find: encontrar → trovare → trouver → finden → find</summary>
    public static readonly string[] Find = { "encontrar", "encontrar", "trovare", "trovare", "trouver", "trouver", "finden", "find", "find" };
    
    /// <summary>Take: tomar → prendere → prendre → nehmen → take</summary>
    public static readonly string[] Take = { "tomar", "tomar", "prendere", "prendere", "prendre", "prendre", "nehmen", "take", "take" };
    
    /// <summary>Put/Place: poner → pôr → mettere → mettre → setzen → put</summary>
    public static readonly string[] Put = { "poner", "poner", "pôr", "mettere", "mettere", "mettre", "mettre", "setzen", "put", "put" };
    
    /// <summary>Believe: creer → crer → credere → croire → glauben → believe</summary>
    public static readonly string[] Believe = { "creer", "creer", "credere", "credere", "croire", "croire", "glauben", "believe", "believe" };
    
    /// <summary>Return/Come back: volver → voltar → tornare → retourner → zurückkehren → return</summary>
    public static readonly string[] Return = { "volver", "volver", "voltar", "tornare", "tornare", "retourner", "retourner", "zurückkehren", "return", "return" };
    
    /// <summary>Be (ser): ser → essere → être → sein → be</summary>
    public static readonly string[] Be = { "ser", "ser", "essere", "essere", "être", "être", "sein", "be", "be" };
    
    /// <summary>Was (past of be): fue → foi → fu → fut → war → was</summary>
    public static readonly string[] Was = { "fue", "fue", "foi", "fu", "fu", "fut", "fut", "war", "was", "was" };
    
    /// <summary>Change: cambiar → mudar → cambiare → changer → ändern → change</summary>
    public static readonly string[] Change = { "cambiar", "cambiar", "mudar", "cambiare", "cambiare", "changer", "changer", "ändern", "change", "change" };
    
    /// <summary>Wait: esperar → aspettare → attendre → warten → wait</summary>
    public static readonly string[] Wait = { "esperar", "esperar", "aspettare", "aspettare", "attendre", "attendre", "warten", "wait", "wait" };
    
    /// <summary>Feel: sentir → sentire → sentir → fühlen → feel</summary>
    public static readonly string[] Feel = { "sentir", "sentir", "sentire", "sentire", "sentir", "sentir", "fühlen", "feel", "feel" };
    
    /// <summary>Remember: recordar → lembrar → ricordare → rappeler → erinnern → remember</summary>
    public static readonly string[] Remember = { "recordar", "recordar", "lembrar", "ricordare", "ricordare", "rappeler", "erinnern", "remember", "remember" };
    
    /// <summary>Forget: olvidar → esquecer → dimenticare → oublier → vergessen → forget</summary>
    public static readonly string[] Forget = { "olvidar", "olvidar", "esquecer", "dimenticare", "dimenticare", "oublier", "oublier", "vergessen", "forget", "forget" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // DESCRIPTORS / IDENTIFIERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Descriptors
    
    /// <summary>Same: mismo → mesmo → stesso → même → gleich → same</summary>
    public static readonly string[] Same = { "mismo", "mismo", "mesmo", "stesso", "stesso", "même", "même", "gleich", "same", "same" };
    
    /// <summary>Different: diferente → diferente → diverso → différent → anders → different</summary>
    public static readonly string[] Different = { "diferente", "diferente", "diverso", "diverso", "différent", "différent", "anders", "different", "different" };
    
    /// <summary>Other: otro → outro → altro → autre → andere → other</summary>
    public static readonly string[] Other = { "otro", "otro", "outro", "altro", "altro", "autre", "autre", "andere", "other", "other" };
    
    /// <summary>All: todo → tudo → tutto → tout → alle → all</summary>
    public static readonly string[] All = { "todo", "todo", "tudo", "tutto", "tutto", "tout", "tout", "alle", "all", "all" };
    
    /// <summary>Nothing/None: nada → niente → rien → nichts → nothing</summary>
    public static readonly string[] Nothing = { "nada", "nada", "niente", "niente", "rien", "rien", "nichts", "nothing", "nothing" };
    
    /// <summary>Something: algo → qualcosa → quelque chose → etwas → something</summary>
    public static readonly string[] Something = { "algo", "algo", "qualcosa", "qualcosa", "quelque", "quelque", "etwas", "something", "something" };
    
    /// <summary>More: más → mais → più → plus → mehr → more</summary>
    public static readonly string[] More = { "más", "más", "mais", "più", "più", "plus", "plus", "mehr", "more", "more" };
    
    /// <summary>Less: menos → meno → moins → weniger → less</summary>
    public static readonly string[] Less = { "menos", "menos", "meno", "meno", "moins", "moins", "weniger", "less", "less" };
    
    /// <summary>First: primero → primeiro → primo → premier → erste → first</summary>
    public static readonly string[] First = { "primero", "primero", "primeiro", "primo", "primo", "premier", "premier", "erste", "first", "first" };
    
    /// <summary>Last: último → ultimo → dernier → letzte → last</summary>
    public static readonly string[] Last = { "último", "último", "ultimo", "ultimo", "dernier", "dernier", "letzte", "last", "last" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // QUESTION WORDS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Questions
    
    /// <summary>What: qué → que → che → quoi → was → what</summary>
    public static readonly string[] What = { "qué", "qué", "que", "che", "che", "quoi", "quoi", "was", "what", "what" };
    
    /// <summary>Who: quién → quem → chi → qui → wer → who</summary>
    public static readonly string[] Who = { "quién", "quién", "quem", "chi", "chi", "qui", "qui", "wer", "who", "who" };
    
    /// <summary>Where: dónde → onde → dove → où → wo → where</summary>
    public static readonly string[] Where = { "dónde", "dónde", "onde", "dove", "dove", "où", "où", "wo", "where", "where" };
    
    /// <summary>When: cuándo → quando → quand → wann → when</summary>
    public static readonly string[] When = { "cuándo", "cuándo", "quando", "quando", "quand", "quand", "wann", "when", "when" };
    
    /// <summary>Why: por qué → perché → pourquoi → warum → why</summary>
    public static readonly string[] Why = { "porqué", "porqué", "perché", "perché", "pourquoi", "pourquoi", "warum", "why", "why" };
    
    /// <summary>How: cómo → como → come → comment → wie → how</summary>
    public static readonly string[] How = { "cómo", "cómo", "como", "come", "come", "comment", "comment", "wie", "how", "how" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // NUMBERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Numbers
    
    /// <summary>One: uno → um → uno → un → eins → one</summary>
    public static readonly string[] One = { "uno", "uno", "um", "uno", "un", "un", "eins", "one", "one" };
    
    /// <summary>Two: dos → dois → due → deux → zwei → two</summary>
    public static readonly string[] Two = { "dos", "dos", "dois", "due", "due", "deux", "deux", "zwei", "two", "two" };
    
    /// <summary>Three: tres → três → tre → trois → drei → three</summary>
    public static readonly string[] Three = { "tres", "tres", "três", "tre", "tre", "trois", "trois", "drei", "three", "three" };
    
    /// <summary>Four: cuatro → quatro → quattro → quatre → vier → four</summary>
    public static readonly string[] Four = { "cuatro", "cuatro", "quatro", "quattro", "quattro", "quatre", "quatre", "vier", "four", "four" };
    
    /// <summary>Five: cinco → cinque → cinq → fünf → five</summary>
    public static readonly string[] Five = { "cinco", "cinco", "cinque", "cinque", "cinq", "cinq", "fünf", "five", "five" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // BODY PARTS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region Body
    
    /// <summary>Eye: ojo → olho → occhio → œil → Auge → eye</summary>
    public static readonly string[] Eye = { "ojo", "ojo", "olho", "occhio", "occhio", "œil", "Auge", "eye", "eye" };
    
    /// <summary>Hand: mano → mão → mano → main → Hand → hand</summary>
    public static readonly string[] Hand = { "mano", "mano", "mão", "mano", "main", "main", "Hand", "hand", "hand" };
    
    /// <summary>Head: cabeza → cabeça → testa → tête → Kopf → head</summary>
    public static readonly string[] Head = { "cabeza", "cabeza", "cabeça", "testa", "testa", "tête", "Kopf", "head", "head" };
    
    /// <summary>Body: cuerpo → corpo → corps → Körper → body</summary>
    public static readonly string[] Body = { "cuerpo", "cuerpo", "corpo", "corpo", "corps", "corps", "Körper", "body", "body" };
    
    /// <summary>Blood: sangre → sangue → sang → Blut → blood</summary>
    public static readonly string[] Blood = { "sangre", "sangre", "sangue", "sangue", "sang", "sang", "Blut", "blood", "blood" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // UI / COMMON ACTIONS
    // ═══════════════════════════════════════════════════════════════════════════
    
    #region UIActions
    
    /// <summary>Accept: aceptar → aceitar → accettare → akzeptieren → accepter → accept (German before French for smoother path)</summary>
    public static readonly string[] Accept = { "aceptar", "aceptar", "aceitar", "accettare", "accettare", "akzeptieren", "accepter", "accepter", "accept", "accept" };
    
    /// <summary>Cancel: cancelar → cancelar → cancellare → annuler → cancel (keep cognates together for smooth path)</summary>
    public static readonly string[] Cancel = { "cancelar", "cancelar", "cancelar", "cancellare", "cancellare", "annuler", "annuler", "cancel", "cancel" };
    
    /// <summary>OK: ok → ok → ok → ok → ok → ok (universal)</summary>
    public static readonly string[] OK = { "ok", "ok", "ok", "ok", "ok", "ok" };
    
    /// <summary>Yes: sí → sim → sì → oui → ja → yes</summary>
    public static readonly string[] Yes = { "sí", "sí", "sim", "sì", "sì", "oui", "oui", "ja", "yes", "yes" };
    
    /// <summary>No: no → não → no → non → nein → no</summary>
    public static readonly string[] No = { "no", "no", "não", "no", "non", "non", "nein", "no", "no" };
    
    /// <summary>Save: guardar → guardar → salvare → sauvegarder → speichern → save</summary>
    public static readonly string[] Save = { "guardar", "guardar", "guardar", "salvare", "salvare", "sauvegarder", "speichern", "save", "save" };
    
    /// <summary>Delete: eliminar → eliminar → eliminare → supprimer → löschen → delete</summary>
    public static readonly string[] Delete = { "eliminar", "eliminar", "eliminar", "eliminare", "eliminare", "supprimer", "löschen", "delete", "delete" };
    
    /// <summary>Edit: editar → editar → modificare → éditer → bearbeiten → edit</summary>
    public static readonly string[] Edit = { "editar", "editar", "editar", "modificare", "modificare", "éditer", "bearbeiten", "edit", "edit" };
    
    /// <summary>Open: abrir → abrir → aprire → ouvrir → öffnen → open</summary>
    public static readonly string[] Open = { "abrir", "abrir", "abrir", "aprire", "aprire", "ouvrir", "ouvrir", "öffnen", "open", "open" };
    
    /// <summary>Close: cerrar → fechar → chiudere → fermer → schließen → close</summary>
    public static readonly string[] Close = { "cerrar", "cerrar", "fechar", "chiudere", "chiudere", "fermer", "fermer", "schließen", "close", "close" };
    
    /// <summary>Send: enviar → enviar → inviare → envoyer → senden → send</summary>
    public static readonly string[] Send = { "enviar", "enviar", "enviar", "inviare", "inviare", "envoyer", "envoyer", "senden", "send", "send" };
    
    /// <summary>Search: buscar → buscar → cercare → chercher → suchen → search</summary>
    public static readonly string[] Search = { "buscar", "buscar", "buscar", "cercare", "cercare", "chercher", "chercher", "suchen", "search", "search" };
    
    /// <summary>Continue: continuar → continuar → continuare → continuer → fortfahren → continue</summary>
    public static readonly string[] Continue = { "continuar", "continuar", "continuar", "continuare", "continuare", "continuer", "continuer", "fortfahren", "continue", "continue" };
    
    /// <summary>Back: atrás → atrás → indietro → retour → zurück → back</summary>
    public static readonly string[] Back = { "atrás", "atrás", "atrás", "indietro", "indietro", "retour", "retour", "zurück", "back", "back" };
    
    /// <summary>Next: siguiente → próximo → prossimo → suivant → nächste → next</summary>
    public static readonly string[] Next = { "siguiente", "siguiente", "próximo", "prossimo", "prossimo", "suivant", "suivant", "nächste", "next", "next" };
    
    /// <summary>Previous: anterior → anterior → precedente → précédent → vorherige → previous</summary>
    public static readonly string[] Previous = { "anterior", "anterior", "anterior", "precedente", "precedente", "précédent", "précédent", "vorherige", "previous", "previous" };
    
    /// <summary>Help: ayuda → ajuda → aiuto → aide → Hilfe → help</summary>
    public static readonly string[] Help = { "ayuda", "ayuda", "ajuda", "aiuto", "aiuto", "aide", "aide", "Hilfe", "help", "help" };
    
    /// <summary>Settings: configuración → configurações → impostazioni → paramètres → Einstellungen → settings</summary>
    public static readonly string[] Settings = { "configuración", "configuración", "configurações", "impostazioni", "impostazioni", "paramètres", "paramètres", "Einstellungen", "settings", "settings" };
    
    /// <summary>Login: iniciar sesión → entrar → accedere → connexion → anmelden → login</summary>
    public static readonly string[] Login = { "entrar", "entrar", "entrar", "accedere", "accedere", "connexion", "anmelden", "login", "login" };
    
    /// <summary>Logout: cerrar sesión → sair → uscire → déconnexion → abmelden → logout</summary>
    public static readonly string[] Logout = { "salir", "salir", "sair", "uscire", "uscire", "déconnexion", "abmelden", "logout", "logout" };
    
    /// <summary>Submit: enviar → submeter → inviare → soumettre → absenden → submit</summary>
    public static readonly string[] Submit = { "enviar", "enviar", "submeter", "inviare", "inviare", "soumettre", "absenden", "submit", "submit" };
    
    /// <summary>Confirm: confirmar → confirmar → confermare → confirmer → bestätigen → confirm</summary>
    public static readonly string[] Confirm = { "confirmar", "confirmar", "confirmar", "confermare", "confermare", "confirmer", "confirmer", "bestätigen", "confirm", "confirm" };
    
    /// <summary>Apply: aplicar → aplicar → applicare → appliquer → anwenden → apply</summary>
    public static readonly string[] Apply = { "aplicar", "aplicar", "aplicar", "applicare", "applicare", "appliquer", "appliquer", "anwenden", "apply", "apply" };
    
    /// <summary>Reset: restablecer → redefinir → reimpostare → réinitialiser → zurücksetzen → reset</summary>
    public static readonly string[] Reset = { "restablecer", "restablecer", "redefinir", "reimpostare", "reimpostare", "réinitialiser", "zurücksetzen", "reset", "reset" };
    
    /// <summary>Refresh: actualizar → atualizar → aggiornare → actualiser → aktualisieren → refresh</summary>
    public static readonly string[] Refresh = { "actualizar", "actualizar", "atualizar", "aggiornare", "aggiornare", "actualiser", "actualiser", "aktualisieren", "refresh", "refresh" };
    
    /// <summary>Download: descargar → baixar → scaricare → télécharger → herunterladen → download</summary>
    public static readonly string[] Download = { "descargar", "descargar", "baixar", "scaricare", "scaricare", "télécharger", "herunterladen", "download", "download" };
    
    /// <summary>Upload: subir → carregar → caricare → téléverser → hochladen → upload</summary>
    public static readonly string[] Upload = { "subir", "subir", "carregar", "caricare", "caricare", "téléverser", "hochladen", "upload", "upload" };
    
    /// <summary>Start: iniciar → iniciar → avviare → démarrer → starten → start</summary>
    public static readonly string[] Start = { "iniciar", "iniciar", "iniciar", "avviare", "avviare", "démarrer", "démarrer", "starten", "start", "start" };
    
    /// <summary>Stop: detener → parar → fermare → arrêter → stoppen → stop</summary>
    public static readonly string[] Stop = { "detener", "detener", "parar", "fermare", "fermare", "arrêter", "arrêter", "stoppen", "stop", "stop" };
    
    /// <summary>Pause: pausar → pausar → pausa → pause → pausieren → pause</summary>
    public static readonly string[] Pause = { "pausar", "pausar", "pausar", "pausa", "pausa", "pause", "pausieren", "pause", "pause" };
    
    /// <summary>Play: reproducir → reproduzir → riproduci → jouer → abspielen → play</summary>
    public static readonly string[] Play = { "reproducir", "reproducir", "reproduzir", "riproduci", "riproduci", "jouer", "abspielen", "play", "play" };
    
    /// <summary>Create: crear → criar → creare → créer → erstellen → create</summary>
    public static readonly string[] Create = { "crear", "crear", "criar", "creare", "creare", "créer", "créer", "erstellen", "create", "create" };
    
    /// <summary>Add: añadir → adicionar → aggiungere → ajouter → hinzufügen → add</summary>
    public static readonly string[] Add = { "añadir", "añadir", "adicionar", "aggiungere", "aggiungere", "ajouter", "ajouter", "hinzufügen", "add", "add" };
    
    /// <summary>Remove: quitar → remover → rimuovere → supprimer → entfernen → remove</summary>
    public static readonly string[] Remove = { "quitar", "quitar", "remover", "rimuovere", "rimuovere", "supprimer", "entfernen", "remove", "remove" };
    
    /// <summary>Copy: copiar → copiar → copiare → copier → kopieren → copy</summary>
    public static readonly string[] Copy = { "copiar", "copiar", "copiar", "copiare", "copiare", "copier", "kopieren", "copy", "copy" };
    
    /// <summary>Paste: pegar → colar → incollare → coller → einfügen → paste</summary>
    public static readonly string[] Paste = { "pegar", "pegar", "colar", "incollare", "incollare", "coller", "einfügen", "paste", "paste" };
    
    /// <summary>Cut: cortar → cortar → tagliare → couper → ausschneiden → cut</summary>
    public static readonly string[] Cut = { "cortar", "cortar", "cortar", "tagliare", "tagliare", "couper", "ausschneiden", "cut", "cut" };
    
    /// <summary>Undo: deshacer → desfazer → annulla → annuler → rückgängig → undo</summary>
    public static readonly string[] Undo = { "deshacer", "deshacer", "desfazer", "annulla", "annulla", "annuler", "rückgängig", "undo", "undo" };
    
    /// <summary>Redo: rehacer → refazer → ripeti → rétablir → wiederherstellen → redo</summary>
    public static readonly string[] Redo = { "rehacer", "rehacer", "refazer", "ripeti", "ripeti", "rétablir", "wiederherstellen", "redo", "redo" };
    
    /// <summary>Select: seleccionar → selecionar → selezionare → sélectionner → auswählen → select</summary>
    public static readonly string[] Select = { "seleccionar", "seleccionar", "selecionar", "selezionare", "selezionare", "sélectionner", "auswählen", "select", "select" };
    
    /// <summary>All: todo → tudo → tutto → tout → alles → all</summary>
    public static readonly string[] SelectAll = { "todo", "todo", "tudo", "tutto", "tutto", "tout", "tout", "alles", "all", "all" };
    
    /// <summary>None: ninguno → nenhum → nessuno → aucun → keine → none</summary>
    public static readonly string[] None = { "ninguno", "ninguno", "nenhum", "nessuno", "nessuno", "aucun", "keine", "none", "none" };
    
    /// <summary>File: archivo → arquivo → file → fichier → Datei → file</summary>
    public static readonly string[] File = { "archivo", "archivo", "arquivo", "file", "file", "fichier", "Datei", "file", "file" };
    
    /// <summary>Folder: carpeta → pasta → cartella → dossier → Ordner → folder</summary>
    public static readonly string[] Folder = { "carpeta", "carpeta", "pasta", "cartella", "cartella", "dossier", "Ordner", "folder", "folder" };
    
    /// <summary>Menu: menú → menu → menu → menu → Menü → menu</summary>
    public static readonly string[] Menu = { "menú", "menú", "menu", "menu", "menu", "menu", "Menü", "menu", "menu" };
    
    /// <summary>Options: opciones → opções → opzioni → options → Optionen → options</summary>
    public static readonly string[] Options = { "opciones", "opciones", "opções", "opzioni", "opzioni", "options", "Optionen", "options", "options" };
    
    /// <summary>Exit: salir → sair → esci → quitter → beenden → exit</summary>
    public static readonly string[] Exit = { "salir", "salir", "sair", "esci", "esci", "quitter", "beenden", "exit", "exit" };
    
    /// <summary>Retry: reintentar → tentar novamente → riprovare → réessayer → wiederholen → retry</summary>
    public static readonly string[] Retry = { "reintentar", "reintentar", "tentar", "riprovare", "riprovare", "réessayer", "wiederholen", "retry", "retry" };
    
    /// <summary>Skip: omitir → pular → salta → ignorer → überspringen → skip</summary>
    public static readonly string[] Skip = { "omitir", "omitir", "pular", "salta", "salta", "ignorer", "überspringen", "skip", "skip" };
    
    /// <summary>Finish: finalizar → finalizar → finire → terminer → fertigstellen → finish</summary>
    public static readonly string[] Finish = { "finalizar", "finalizar", "finalizar", "finire", "finire", "terminer", "fertigstellen", "finish", "finish" };
    
    /// <summary>Done: hecho → feito → fatto → terminé → fertig → done</summary>
    public static readonly string[] Done = { "hecho", "hecho", "feito", "fatto", "fatto", "terminé", "terminé", "fertig", "done", "done" };
    
    /// <summary>Loading: cargando → carregando → caricamento → chargement → laden → loading</summary>
    public static readonly string[] Loading = { "cargando", "cargando", "carregando", "caricamento", "caricamento", "chargement", "laden", "loading", "loading" };
    
    /// <summary>Error: error → erro → errore → erreur → Fehler → error</summary>
    public static readonly string[] Error = { "error", "error", "erro", "errore", "errore", "erreur", "Fehler", "error", "error" };
    
    /// <summary>Success: éxito → sucesso → successo → succès → Erfolg → success</summary>
    public static readonly string[] Success = { "éxito", "éxito", "sucesso", "successo", "successo", "succès", "Erfolg", "success", "success" };
    
    /// <summary>Warning: advertencia → aviso → avvertimento → avertissement → Warnung → warning</summary>
    public static readonly string[] Warning = { "advertencia", "advertencia", "aviso", "avvertimento", "avvertimento", "avertissement", "Warnung", "warning", "warning" };
    
    /// <summary>Info: información → informação → informazione → information → Information → info</summary>
    public static readonly string[] Info = { "información", "información", "informação", "informazione", "informazione", "information", "Information", "info", "info" };
    
    #endregion
    
    // ═══════════════════════════════════════════════════════════════════════════
    // LOOKUP INDEX
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Index of all clusters for fast lookup by any word in the cluster.
    /// Key: lowercase word, Value: the cluster array containing that word.
    /// </summary>
    private static readonly Lazy<Dictionary<string, string[]>> _clusterIndex = new(BuildClusterIndex);
    
    /// <summary>
    /// All cluster arrays for iteration.
    /// </summary>
    private static readonly string[][] AllClusters = new[]
    {
        // Nature
        Sun, Moon, Star, Water, Fire, Earth, Sky, Sea, Night, Day, Light, Shadow,
        // Emotions
        Love, LoveVerb, Want, Heart, Life, Death, Fear, Joy, Peace, Pain, Soul, Hope,
        // Pronouns
        I, YouSubject, YouObject, He, She, We, They,
        // Verbs
        Am, AmEstar, Have, Go, Know, See, Do, Say, Come, Give,
        // Greetings
        Good, Morning, Thanks, Hello, Goodbye,
        // Prepositions
        And, Or, With, Without, For, In, Of, To,
        // Qualities
        Beautiful, Dark, Truth,
        // Family
        Mother, Father, Brother, Sister, Family,
        // Time
        Time, Hour, Year, Today, Tomorrow, Yesterday, Always, Never, Now,
        // Adjectives
        Big, Small, New, Old, Young, Hot, Cold, Long, Short, Fast, Slow, Strong, Sweet,
        // Adverbs
        Here, There, Very, Well, Also, Only, Still, Already,
        // More Verbs
        Think, Speak, Listen, Eat, Drink, Sleep, Dream, Live, Die, Work, Read, Write, Find, Take, Put, Believe,
        Return, Be, Was, Change, Wait, Feel, Remember, Forget,
        // Questions
        What, Who, Where, When, Why, How,
        // Numbers
        One, Two, Three, Four, Five,
        // Body
        Eye, Hand, Head, Body, Blood,
        // Descriptors
        Same, Different, Other, All, Nothing, Something, More, Less, First, Last,
        // UI Actions
        Accept, Cancel, OK, Yes, No, Save, Delete, Edit, Open, Close, Send, Search, Continue, Back, Next, Previous,
        Help, Settings, Login, Logout, Submit, Confirm, Apply, Reset, Refresh, Download, Upload,
        Start, Stop, Pause, Play, Create, Add, Remove, Copy, Paste, Cut, Undo, Redo, Select, SelectAll, None,
        File, Folder, Menu, Options, Exit, Retry, Skip, Finish, Done, Loading, Error, Success, Warning, Info
    };
    
    private static Dictionary<string, string[]> BuildClusterIndex()
    {
        var index = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var cluster in AllClusters)
        {
            foreach (var word in cluster.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                // First cluster wins if there's a conflict
                if (!index.ContainsKey(word))
                {
                    index[word] = cluster;
                }
            }
        }
        
        return index;
    }
    
    /// <summary>
    /// Finds the cognate cluster containing the given word.
    /// Returns null if no cluster contains this word.
    /// </summary>
    public static string[]? FindClusterContaining(string word)
    {
        if (string.IsNullOrEmpty(word)) return null;
        
        return _clusterIndex.Value.TryGetValue(word, out var cluster) ? cluster : null;
    }
    
    /// <summary>
    /// Builds a morphing path between two words through their cognate cluster.
    /// Returns null if no shared cluster exists.
    /// </summary>
    public static string[]? BuildMorphingPath(string from, string to)
    {
        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
            return null;
        
        var fromCluster = FindClusterContaining(from);
        var toCluster = FindClusterContaining(to);
        
        if (fromCluster == null || toCluster == null)
            return null;
        
        // Same cluster - direct path
        if (fromCluster == toCluster)
        {
            return BuildPathWithinCluster(from, to, fromCluster);
        }
        
        // Different clusters - build a bridge through the English endpoints
        // Path: [from → ... → English endpoint] + [English target]
        // This keeps the language progression smooth: ES→PT→IT→FR→EN
        
        var fromEnd = fromCluster[^1]; // Last word in from cluster (usually English)
        
        // Build path from source to English endpoint of its cluster
        var fromPath = BuildPathWithinCluster(from, fromEnd, fromCluster);
        
        if (fromPath != null)
        {
            var bridgePath = new List<string>(fromPath);
            // Add the target directly (it's already in English or close to it)
            if (!bridgePath[^1].Equals(to, StringComparison.OrdinalIgnoreCase))
            {
                bridgePath.Add(to);
            }
            return bridgePath.ToArray();
        }
        
        return null;
    }
    
    /// <summary>
    /// Builds a path within a single cluster from one word to another.
    /// </summary>
    private static string[]? BuildPathWithinCluster(string from, string to, string[] cluster)
    {
        // Find first and last occurrence of each word
        int fromIndex = Array.FindIndex(cluster, w => w.Equals(from, StringComparison.OrdinalIgnoreCase));
        int toIndex = Array.FindLastIndex(cluster, w => w.Equals(to, StringComparison.OrdinalIgnoreCase));
        
        if (fromIndex < 0) fromIndex = 0;
        if (toIndex < 0) toIndex = cluster.Length - 1;
        
        // Build path from source to target
        var path = new List<string>();
        
        if (fromIndex <= toIndex)
        {
            for (int i = fromIndex; i <= toIndex; i++)
                path.Add(cluster[i]);
        }
        else
        {
            for (int i = fromIndex; i >= toIndex; i--)
                path.Add(cluster[i]);
        }
        
        return path.ToArray();
    }
    
    /// <summary>
    /// Checks if two words are in the same cognate cluster.
    /// </summary>
    public static bool AreInSameCluster(string word1, string word2)
    {
        var cluster1 = FindClusterContaining(word1);
        var cluster2 = FindClusterContaining(word2);
        
        return cluster1 != null && cluster1 == cluster2;
    }
    
    /// <summary>
    /// Filters a morphing path to only include words from allowed languages.
    /// </summary>
    public static string[]? FilterPathByLanguages(string[]? path, IEnumerable<string>? allowedLanguages)
    {
        if (path == null || allowedLanguages == null)
            return path;
        
        var allowed = new HashSet<string>(allowedLanguages, StringComparer.OrdinalIgnoreCase);
        if (allowed.Count == 0)
            return path;
        
        var filtered = path.Where(word => 
        {
            if (WordLanguages.TryGetValue(word, out var lang))
                return allowed.Contains(lang);
            return true; // Keep unknown words
        }).ToList();
        
        // Ensure we have at least start and end
        if (filtered.Count == 0)
            return path;
        
        // Add start/end if they were filtered out
        if (!filtered[0].Equals(path[0], StringComparison.OrdinalIgnoreCase))
            filtered.Insert(0, path[0]);
        if (!filtered[^1].Equals(path[^1], StringComparison.OrdinalIgnoreCase))
            filtered.Add(path[^1]);
        
        return filtered.ToArray();
    }
    
    /// <summary>
    /// Gets the language code for a word.
    /// </summary>
    public static string? GetLanguage(string word)
    {
        if (string.IsNullOrEmpty(word)) return null;
        return WordLanguages.TryGetValue(word, out var lang) ? lang : null;
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // LANGUAGE TAGGING
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Word to language code mappings.
    /// Organized by language for easy maintenance.
    /// </summary>
    private static Dictionary<string, string> BuildWordLanguageIndex()
    {
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        // Spanish (es)
        foreach (var word in new[] {
            // Nature
            "sol", "luna", "estrella", "agua", "fuego", "tierra", "cielo", "mar", "noche", "día", "luz", "sombra",
            // Emotions
            "amor", "amo", "quiero", "corazón", "vida", "muerte", "miedo", "alegría", "paz", "dolor", "alma", "esperanza",
            // Pronouns
            "yo", "tú", "te", "él", "ella", "nosotros", "ellos",
            // Verbs
            "soy", "estoy", "tengo", "voy", "sé", "veo", "hago", "digo", "vengo", "doy",
            "volver", "ser", "fue", "cambiar", "esperar", "sentir", "recordar", "olvidar",
            // Greetings
            "bueno", "buenos", "buenas", "mañana", "gracias", "hola", "adiós",
            // Prepositions
            "y", "o", "con", "sin", "para", "en", "de", "a",
            // Qualities
            "bello", "bella", "oscuro", "verdad",
            // Family
            "madre", "padre", "hermano", "hermana", "familia",
            // Time
            "tiempo", "hora", "año", "hoy", "siempre", "nunca", "ahora", "ayer",
            // Adjectives
            "grande", "pequeño", "nuevo", "viejo", "joven", "caliente", "frío", "largo", "corto", "rápido", "lento", "fuerte", "dulce",
            // Adverbs
            "aquí", "allí", "muy", "bien", "también", "solo", "todavía", "ya",
            // More Verbs
            "pensar", "hablar", "escuchar", "comer", "beber", "dormir", "soñar", "vivir", "morir", "trabajar", "leer", "escribir", "encontrar", "tomar", "poner", "creer",
            // Questions
            "qué", "quién", "dónde", "cuándo", "porqué", "cómo",
            // Numbers
            "uno", "dos", "tres", "cuatro", "cinco",
            // Body
            "ojo", "mano", "cabeza", "cuerpo", "sangre",
            // Descriptors
            "mismo", "diferente", "otro", "todo", "nada", "algo", "más", "menos", "primero", "último"
        }) index.TryAdd(word, "es");
        
        // Portuguese (pt)
        foreach (var word in new[] {
            // Nature
            "lua", "estrela", "água", "fogo", "céu", "noite", "dia",
            // Emotions
            "amore", "quero", "coração", "medo",
            // Pronouns
            "eu", "tu", "você", "ele", "ela", "nós", "eles",
            // Verbs
            "sou", "estou", "tenho", "vou", "sei", "vejo", "faço", "digo", "venho", "dou",
            "voltar", "foi",
            // Greetings
            "bom", "obrigado", "olá", "adeus",
            // Prepositions
            "e", "ou", "com", "sem", "por",
            // Qualities
            "belo", "escuro", "verdade",
            // Family
            "mãe", "pai", "irmão", "irmã", "família",
            // Time
            "tempo", "ano", "hoje", "amanhã", "ontem", "sempre", "agora", "já",
            // Adjectives
            "pequeno", "novo", "velho", "jovem", "quente", "frio", "longo", "curto",
            // Adverbs
            "aqui", "ali", "muito", "bem", "também", "só", "ainda",
            // More Verbs
            "falar", "escutar", "sonhar", "viver", "morrer", "trabalhar", "ler", "escrever", "lembrar", "esquecer", "mudar",
            // Questions
            "que", "quem", "onde", "quando", "como",
            // Numbers
            "um", "dois", "três", "quatro",
            // Body
            "olho", "mão", "cabeça", "corpo", "sangue",
            // Descriptors
            "mesmo", "outro", "tudo", "mais"
        }) index.TryAdd(word, "pt");
        
        // Italian (it)
        foreach (var word in new[] {
            // Nature
            "sole", "stella", "acqua", "fuoco", "mare", "notte", "giorno", "luce", "ombra",
            // Emotions
            "amore", "cuore", "vita", "morte", "paura", "gioia", "pace", "dolore", "anima", "speranza",
            // Pronouns
            "io", "tu", "ti", "lui", "lei", "noi", "loro",
            // Verbs
            "sono", "ho", "vado", "so", "vedo", "faccio", "dico", "vengo", "do",
            "tornare", "essere", "fu", "cambiare", "aspettare", "sentire", "ricordare", "dimenticare",
            // Greetings
            "buono", "buona", "mattina", "grazie", "ciao", "addio",
            // Prepositions
            "e", "con", "senza", "per", "in", "di", "a",
            // Qualities
            "voglio", "bello", "bella", "scuro", "verità",
            // Family
            "madre", "padre", "fratello", "sorella", "famiglia",
            // Time
            "tempo", "ora", "anno", "oggi", "domani", "ieri", "sempre", "mai",
            // Adjectives
            "grande", "piccolo", "nuovo", "vecchio", "giovane", "caldo", "freddo", "lungo", "corto", "rapido", "lento", "forte", "dolce",
            // Adverbs
            "qui", "lì", "là", "molto", "bene", "anche", "solo", "ancora", "già",
            // More Verbs
            "pensare", "parlare", "ascoltare", "mangiare", "bere", "dormire", "sognare", "vivere", "morire", "lavorare", "leggere", "scrivere", "trovare", "prendere", "mettere", "credere",
            // Questions
            "che", "chi", "dove", "quando", "perché", "come",
            // Numbers
            "due", "tre", "quattro", "cinque",
            // Body
            "occhio", "mano", "testa", "corpo", "sangue",
            // Descriptors
            "stesso", "diverso", "altro", "tutto", "niente", "qualcosa", "più", "meno", "primo", "ultimo"
        }) index.TryAdd(word, "it");
        
        // French (fr)
        foreach (var word in new[] {
            // Nature
            "soleil", "lune", "étoile", "eau", "feu", "terre", "ciel", "mer", "nuit", "jour", "lumière", "ombre",
            // Emotions
            "amour", "aime", "veux", "cœur", "vie", "mort", "peur", "joie", "paix", "douleur", "âme", "espoir",
            // Pronouns
            "je", "tu", "te", "toi", "il", "elle", "nous", "ils", "elles",
            // Verbs
            "suis", "ai", "vais", "sais", "vois", "fais", "dis", "viens", "donne",
            "retourner", "être", "fut", "changer", "attendre", "sentir", "rappeler", "oublier",
            // Greetings
            "bon", "bonne", "matin", "merci", "bonjour", "salut", "adieu", "au revoir",
            // Prepositions
            "et", "ou", "avec", "sans", "pour", "dans", "de", "à",
            // Qualities
            "beau", "belle", "sombre", "vérité",
            // Family
            "mère", "père", "frère", "sœur", "famille",
            // Time
            "temps", "heure", "an", "année", "aujourd'hui", "demain", "hier", "toujours", "jamais", "maintenant", "déjà",
            // Adjectives
            "grand", "petit", "nouveau", "vieux", "jeune", "chaud", "froid", "long", "court", "rapide", "lent", "fort", "doux",
            // Adverbs
            "ici", "très", "bien", "aussi", "seulement", "encore",
            // More Verbs
            "penser", "parler", "écouter", "manger", "boire", "dormir", "rêver", "vivre", "mourir", "travailler", "lire", "écrire", "trouver", "prendre", "mettre", "croire",
            // Questions
            "quoi", "qui", "où", "quand", "pourquoi", "comment",
            // Numbers
            "un", "deux", "trois", "quatre", "cinq",
            // Body
            "œil", "main", "tête", "corps", "sang",
            // Descriptors
            "même", "différent", "autre", "tout", "rien", "quelque", "plus", "moins", "premier", "dernier"
        }) index.TryAdd(word, "fr");
        
        // German (de)
        foreach (var word in new[] {
            // Nature
            "Sonne", "Mond", "Stern", "Wasser", "Feuer", "Erde", "Himmel", "Meer", "Nacht", "Tag", "Licht", "Schatten",
            // Emotions
            "Liebe", "liebe", "will", "Herz", "Leben", "Tod", "Angst", "Freude", "Frieden", "Schmerz", "Seele", "Hoffnung",
            // Pronouns
            "ich", "du", "dich", "er", "sie", "wir",
            // Verbs
            "bin", "habe", "gehe", "weiß", "sehe", "mache", "sage", "komme", "gebe",
            "zurückkehren", "sein", "war", "ändern", "warten", "fühlen", "erinnern", "vergessen",
            // Greetings
            "gut", "guten", "Morgen", "danke", "hallo", "tschüss", "auf Wiedersehen",
            // Prepositions
            "und", "oder", "mit", "ohne", "für", "in", "von", "zu",
            // Qualities
            "schön", "dunkel", "Wahrheit",
            // Family
            "Mutter", "Vater", "Bruder", "Schwester", "Familie",
            // Time
            "Zeit", "Stunde", "Jahr", "heute", "morgen", "gestern", "immer", "nie", "jetzt", "schon",
            // Adjectives
            "groß", "klein", "neu", "alt", "jung", "heiß", "kalt", "lang", "kurz", "schnell", "langsam", "stark", "süß",
            // Adverbs
            "hier", "dort", "sehr", "auch", "nur", "noch",
            // More Verbs
            "denken", "sprechen", "hören", "essen", "trinken", "schlafen", "träumen", "leben", "sterben", "arbeiten", "lesen", "schreiben", "finden", "nehmen", "setzen", "glauben",
            // Questions
            "was", "wer", "wo", "wann", "warum", "wie",
            // Numbers
            "eins", "zwei", "drei", "vier", "fünf",
            // Body
            "Auge", "Hand", "Kopf", "Körper", "Blut",
            // Descriptors
            "gleich", "anders", "andere", "alle", "nichts", "etwas", "mehr", "weniger", "erste", "letzte"
        }) index.TryAdd(word, "de");
        
        // English (en)
        foreach (var word in new[] {
            // Nature
            "sun", "moon", "star", "water", "fire", "earth", "sky", "sea", "night", "day", "light", "shadow",
            // Emotions
            "love", "want", "heart", "life", "death", "fear", "joy", "peace", "pain", "soul", "hope",
            // Pronouns
            "I", "you", "he", "she", "we", "they",
            // Verbs
            "am", "have", "go", "know", "see", "do", "say", "come", "give",
            "return", "be", "was", "change", "wait", "feel", "remember", "forget",
            // Greetings
            "good", "morning", "thanks", "thank", "hello", "hi", "goodbye", "bye",
            // Prepositions
            "and", "or", "with", "without", "for", "in", "of", "to", "at",
            // Qualities
            "beautiful", "dark", "truth",
            // Family
            "mother", "father", "brother", "sister", "family",
            // Time
            "time", "hour", "year", "today", "tomorrow", "yesterday", "always", "never", "now", "already", "still", "yet",
            // Adjectives
            "big", "large", "small", "new", "old", "young", "hot", "warm", "cold", "long", "short", "fast", "slow", "strong", "sweet",
            // Adverbs
            "here", "there", "very", "well", "also", "too", "only",
            // More Verbs
            "think", "speak", "talk", "listen", "hear", "eat", "drink", "sleep", "dream", "live", "die", "work", "read", "write", "find", "take", "put", "believe",
            // Questions
            "what", "who", "where", "when", "why", "how",
            // Numbers
            "one", "two", "three", "four", "five",
            // Body
            "eye", "hand", "head", "body", "blood",
            // Descriptors
            "same", "different", "other", "all", "nothing", "something", "more", "less", "first", "last"
        }) index.TryAdd(word, "en");
        
        return index;
    }
}
