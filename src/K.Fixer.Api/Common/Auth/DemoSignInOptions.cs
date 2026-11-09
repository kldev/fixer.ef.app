namespace K.Fixer.Api.Common.Auth;

/// <summary>
/// One-click sign-in as the demo account of each role, without a password - for development, the showcase stack and
/// the local hr-local deployment. Off by default: production never sets DemoSignIn__Enabled.
/// </summary>
public sealed class DemoSignInOptions
{
    public const string SectionName = "DemoSignIn";

    public bool Enabled { get; init; }
}
