namespace J4JSoftware.BlazorSupport;

public interface IAuthFeatureSettings
{
    bool Enabled { get; }
    bool PasswordEnabled { get; }
    bool PasskeysEnabled { get; }
    bool GoogleEnabled { get; }
    bool TwilioTwoFactorEnabled { get; }
    bool HasAnySignInMethod { get; }

    GoogleAuthSettings? Google { get; }
    TwilioAuthSettings? Twilio { get; }
}
