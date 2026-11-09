namespace K.Fixer.Domain;

/// <summary>
/// A business rule refused the operation (wrong status, not the owner, duplicate name...).
/// <see cref="Code"/> is stable and safe to show to API clients; the message is for people.
/// </summary>
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
