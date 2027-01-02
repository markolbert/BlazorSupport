namespace J4JSoftware.BlazorSupport.Services;

public interface IEmailFeatureSettings
{
    bool Enabled { get; }
    EmailProvider Provider { get; }
    string? DoNotReplyEmail { get; }
    int MaxEmailsPerMinute { get; }
    ImapEmailSettings? Imap { get; }
    ExchangeEmailSettings? Exchange { get; }
    bool IsConfigured { get; }
}
