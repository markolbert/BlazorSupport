namespace J4JSoftware.BlazorSupport;

public sealed record AuthFeatureSettings : IAuthFeatureSettings
{
    public const string SectionName = "Authentication";

    public bool Enabled { get; init; } = true;
    public bool PasswordEnabled { get; init; }
    public bool PasskeysEnabled { get; init; }

    public GoogleAuthSettings? Google { get; init; }
    public TwilioAuthSettings? Twilio { get; init; }

    public bool GoogleEnabled => Google?.IsConfigured == true;
    public bool TwilioTwoFactorEnabled => Twilio?.IsConfigured == true;
    public bool HasAnySignInMethod => PasswordEnabled || PasskeysEnabled || GoogleEnabled;
}

