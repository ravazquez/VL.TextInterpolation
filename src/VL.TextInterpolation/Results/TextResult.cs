namespace VL.TextInterpolation.Results;

/// <summary>
/// The result of an interpolation: the rendered <see cref="Text"/> and overall
/// <see cref="Progress"/> as first-class values, plus a type-keyed bundle of
/// components (docs/DESIGN.md §10). Components are retrieved by their concrete type;
/// an absent component returns null rather than a fake default. Immutable.
/// </summary>
public sealed class TextResult
{
    private readonly Dictionary<Type, IResultComponent> _components;

    /// <summary>Creates a result from its text, progress, and any components.</summary>
    public TextResult(string text, float progress, IEnumerable<IResultComponent>? components = null)
    {
        Text = text ?? string.Empty;
        Progress = progress;
        _components = new Dictionary<Type, IResultComponent>();
        if (components is not null)
            foreach (var component in components)
                if (component is not null)
                    _components[component.GetType()] = component;
    }

    /// <summary>The interpolated text — the dead-simple output most uses need.</summary>
    public string Text { get; }

    /// <summary>
    /// The overall progress, 0..1. (<see cref="TextLerp.Sample"/> clamps its input, so values
    /// outside that range cannot occur today; extrapolation past 1 — the wanderer,
    /// docs/DESIGN.md §8 — is a deferred design that would relax this.)
    /// </summary>
    public float Progress { get; }

    /// <summary>All components present, in no particular order.</summary>
    public IReadOnlyCollection<IResultComponent> Components => _components.Values;

    /// <summary>
    /// The component of type <typeparamref name="T"/>, or null if this result doesn't
    /// carry it (honest absence — docs/DESIGN.md §10). Retrieved by concrete type.
    /// </summary>
    public T? Get<T>() where T : class, IResultComponent
        => _components.TryGetValue(typeof(T), out var component) ? (T)component : null;

    /// <summary>Whether this result carries a component of type <typeparamref name="T"/>.</summary>
    public bool Has<T>() where T : IResultComponent => _components.ContainsKey(typeof(T));

    /// <summary>The always-present per-character core (null only on a malformed result).</summary>
    public CoreResult? Core => Get<CoreResult>();

    /// <summary>
    /// The output's characters, one per visible character, in text order — each with where it
    /// came from and how far it is through its own transition.
    /// </summary>
    public IReadOnlyList<Character> Characters => Core?.Characters ?? Array.Empty<Character>();

    /// <summary>
    /// Each rendered word's languages, in text order; empty when no language-aware space
    /// (Phonetic, Semantic) is in the mix.
    /// </summary>
    public IReadOnlyList<WordLanguage> Languages => Get<LanguageResult>()?.Words ?? Array.Empty<WordLanguage>();

    /// <summary>Returns a copy with <paramref name="component"/> added (replacing any of the same type).</summary>
    public TextResult With(IResultComponent component)
    {
        var next = _components.Values.Where(c => c.GetType() != component.GetType()).ToList();
        next.Add(component);
        return new TextResult(Text, Progress, next);
    }
}
