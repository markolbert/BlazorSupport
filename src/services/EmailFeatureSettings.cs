namespace J4JSoftware.BlazorSupport.Services;

public sealed record EmailFeatureSettings : IEmailFeatureSettings
{
    public const string SectionName = "Email";

    public bool Enabled { get; init; } = true;
    public EmailProvider Provider { get; init; } = EmailProvider.None;
    public string? DoNotReplyEmail { get; init; }
    public int MaxEmailsPerMinute { get; init; } = 30;
    public ImapEmailSettings? Imap { get; init; }
    public ExchangeEmailSettings? Exchange { get; init; }

    public bool IsConfigured => Enabled && Provider switch
    {
        EmailProvider.Imap => Imap?.IsConfigured == true,
        EmailProvider.Exchange => Exchange?.IsConfigured == true,
        _ => false
    };
}

