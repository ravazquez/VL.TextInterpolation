namespace VL.TextInterpolation;

/// <summary>
/// Static factory for common text spaces.
/// Provides easy access to pre-configured spaces with sensible defaults.
/// 
/// <para>
/// In vvvv gamma, these appear as nodes in the Text.Interpolation.Spaces category.
/// </para>
/// </summary>
public static class TextSpaces
{
    /// <summary>
    /// Default space used when none is specified.
    /// Currently set to Shuffle for visual interest.
    /// </summary>
    public static ITextSpace Default => Shuffle;
    
    // ─────────────────────────────────────────────────────────────────
    // Character-level Spaces
    // ─────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Cycles through ASCII characters from source to target.
    /// Classic "typewriter" or "hacker terminal" effect.
    /// </summary>
    public static AsciiSpace Ascii => new();
    
    /// <summary>
    /// ASCII space limited to uppercase letters.
    /// </summary>
    public static AsciiSpace AsciiUppercase => AsciiSpace.Uppercase;
    
    /// <summary>
    /// ASCII space limited to lowercase letters.
    /// </summary>
    public static AsciiSpace AsciiLowercase => AsciiSpace.Lowercase;
    
    /// <summary>
    /// ASCII space limited to digits.
    /// </summary>
    public static AsciiSpace AsciiDigits => AsciiSpace.Digits;
    
    /// <summary>
    /// Randomly shuffles characters before settling on target.
    /// "Slot machine" or "scramble" effect.
    /// </summary>
    public static ShuffleSpace Shuffle => new();
    
    /// <summary>
    /// Shuffle space with sequential settling (left to right).
    /// </summary>
    public static ShuffleSpace ShuffleSequential => new(SettleOrder: SettleOrder.Sequential);
    
    /// <summary>
    /// Shuffle space with random settling order.
    /// </summary>
    public static ShuffleSpace ShuffleRandom => new(SettleOrder: SettleOrder.Random);
    
    /// <summary>
    /// Shuffle space where all characters settle simultaneously.
    /// </summary>
    public static ShuffleSpace ShuffleSimultaneous => new(SettleOrder: SettleOrder.Simultaneous);
    
    /// <summary>
    /// Transitions letters through the alphabet.
    /// </summary>
    public static AlphabeticSpace Alphabetic => new();
    
    /// <summary>
    /// Snaps directly from source to target at 50%.
    /// </summary>
    public static DirectSpace Direct => new();
    
    /// <summary>
    /// Snaps to target immediately when progress > 0.
    /// </summary>
    public static DirectSpace DirectImmediate => DirectSpace.Immediate;
    
    /// <summary>
    /// Holds source until progress reaches 1.
    /// </summary>
    public static DirectSpace DirectAtEnd => DirectSpace.AtEnd;
    
    /// <summary>
    /// Erases source then types target, like a typewriter.
    /// </summary>
    public static TypewriterSpace Typewriter => new();
    
    /// <summary>
    /// Typewriter without cursor character.
    /// </summary>
    public static TypewriterSpace TypewriterNoCursor => new(CursorChar: null);
    
    /// <summary>
    /// Crossfade with left-to-right sweep.
    /// </summary>
    public static FadeSpace Fade => new();
    
    /// <summary>
    /// Crossfade starting from center.
    /// </summary>
    public static FadeSpace FadeFromCenter => new(Direction: FadeDirection.Center);
    
    /// <summary>
    /// Crossfade starting from edges.
    /// </summary>
    public static FadeSpace FadeFromEdges => new(Direction: FadeDirection.Edges);
    
    /// <summary>
    /// Sine wave morph effect.
    /// </summary>
    public static WaveSpace Wave => new();
    
    /// <summary>
    /// Faster wave with ASCII transitions.
    /// </summary>
    public static WaveSpace WaveAscii => new(Frequency: 3f, UseAsciiTransition: true);
    
    // ─────────────────────────────────────────────────────────────────
    // Word-level Spaces
    // ─────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Interpolates word by word using default character space.
    /// </summary>
    public static WordSpace Word => new();
    
    /// <summary>
    /// Word-level with shuffle transitions per word.
    /// </summary>
    public static WordSpace WordShuffle => new(InnerSpace: Shuffle);
    
    /// <summary>
    /// Word-level with fade transitions per word.
    /// </summary>
    public static WordSpace WordFade => new(InnerSpace: Fade);
    
    /// <summary>
    /// Word ladder (requires dictionary for full functionality).
    /// </summary>
    public static WordLadderSpace WordLadder => new();
    
    // ─────────────────────────────────────────────────────────────────
    // Multilingual Spaces
    // ─────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Transitions through Romance language cognates.
    /// Creates a linguistic journey: amor (ES) → amore (IT) → amour (FR) → love (EN)
    /// </summary>
    public static MultilingualSpace Multilingual => new();
    
    /// <summary>
    /// Spanish to English multilingual transition.
    /// </summary>
    public static MultilingualSpace MultilingualSpanishEnglish => 
        MultilingualSpace.SpanishEnglish();
    
    /// <summary>
    /// Multilingual with orthographic similarity (visual spelling transitions).
    /// </summary>
    public static MultilingualSpace MultilingualOrthographic => 
        new(Mode: SimilarityMode.Orthographic);
    
    // ─────────────────────────────────────────────────────────────────
    // Combinators (create via factory methods)
    // ─────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Applies smoothstep easing to any space.
    /// </summary>
    public static EasedSpace Eased(ITextSpace inner) => new(inner, EasingType.SmoothStep);
    
    /// <summary>
    /// Applies specific easing to any space.
    /// </summary>
    public static EasedSpace Eased(ITextSpace inner, EasingType easing) => new(inner, easing);
    
    /// <summary>
    /// Chains multiple spaces in sequence.
    /// </summary>
    public static SequenceSpace Sequence(params ITextSpace[] spaces) => new(spaces);
    
    /// <summary>
    /// Blends two spaces together.
    /// </summary>
    public static BlendSpace Blend(ITextSpace a, ITextSpace b, float blend = 0.5f) => new(a, b, blend);
    
    /// <summary>
    /// Creates a ping-pong effect (animates forward then backward).
    /// </summary>
    public static MappedSpace PingPong(ITextSpace inner) => MappedSpace.PingPong(inner);
    
    /// <summary>
    /// Delays the start of animation.
    /// </summary>
    public static MappedSpace Delayed(ITextSpace inner, float delay) => MappedSpace.Delayed(inner, delay);
    
    /// <summary>
    /// Quantizes progress into discrete steps.
    /// </summary>
    public static MappedSpace Stepped(ITextSpace inner, int steps) => MappedSpace.Stepped(inner, steps);
    
    // ─────────────────────────────────────────────────────────────────
    // Discovery
    // ─────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Gets all built-in atomic spaces for enumeration/discovery.
    /// </summary>
    public static IEnumerable<ITextSpace> All
    {
        get
        {
            // Character-level
            yield return Ascii;
            yield return Shuffle;
            yield return Alphabetic;
            yield return Direct;
            yield return Typewriter;
            yield return Fade;
            yield return Wave;
            // Word-level
            yield return Word;
            yield return WordLadder;
            // Multilingual
            yield return Multilingual;
        }
    }
    
    /// <summary>
    /// Gets a space by its display name.
    /// Returns Default if not found.
    /// </summary>
    public static ITextSpace ByName(string name)
    {
        return All.FirstOrDefault(s => 
            s.DisplayName.Equals(name, StringComparison.OrdinalIgnoreCase)) 
            ?? Default;
    }
}
