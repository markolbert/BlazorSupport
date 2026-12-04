namespace J4JSoftware.BlazorEmailBased.Services;

public interface IEmailService
{
    Task SendEmailAsync(
        string toAddress,
        string subject,
        string bodyHtml,
        string fromAddress,
        params string[] ccAddresses
    );
}
