namespace CQ.AuthProvider.SDK.Apps;

/// <summary>
/// Logos to replace in an app. A null variant keeps the logo the app already has.
/// </summary>
public sealed record UpdateAppLogoArgs
{
    public LogoFile? Color { get; init; }

    /// <summary>
    /// The variant for light backgrounds. It is the one used in the account mails.
    /// </summary>
    public LogoFile? Light { get; init; }

    public LogoFile? Dark { get; init; }
}
