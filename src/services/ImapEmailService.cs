#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// ImapEmailService.cs
//
// This file is part of JumpForJoy Software's BlazorSupport package.
// 
// BlazorSupport is free software: you can redistribute it and/or modify it 
// under the terms of the GNU General Public License as published by the 
// Free Software Foundation, either version 3 of the License, or 
// (at your option) any later version.
// 
// BlazorSupport is distributed in the hope that it will be useful, but 
// WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY 
// or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License 
// for more details.
// 
// You should have received a copy of the GNU General Public License along 
// with BlazorSupport. If not, see <https://www.gnu.org/licenses/>.
#endregion

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using MimeKit.Text;

namespace J4JSoftware.BlazorSupport.Services;

public class ImapEmailService( IConfiguration config) : IEmailService
{
    private readonly string _mailHost = config[ "SiteSettings:MailHost" ] ?? string.Empty;
    private readonly string _credentials = config[ "Authentication:BoilingFrogEmail" ] ?? string.Empty;

    // not needed but potentially interesting if you need to read email
    //
    //public async Task<List<string>> GetInboxSubjectsAsync(string host, string email, string password)
    //{
    //    var subjects = new List<string>();
    //    await using var client = new ImapClient();

    //    await client.ConnectAsync(host, 993, SecureSocketOptions.SslOnConnect);
    //    await client.AuthenticateAsync(email, password); // Or use SaslMechanismOAuth2 for OAuth

    //    var inbox = client.Inbox;
    //    await inbox.OpenAsync(FolderAccess.ReadOnly);

    //    for (var i = 0; i < Math.Min(inbox.Count, 10); i++)
    //    {
    //        var message = await inbox.GetMessageAsync(i);
    //        subjects.Add(message.Subject ?? string.Empty);
    //    }

    //    await client.DisconnectAsync(true);
    //    return subjects;
    // ReSharper disable once GrammarMistakeInComment
    //}

    public async Task SendEmailAsync(string toEmail, string subject, string bodyHtml, string fromEmail, params string[] ccAddresses)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));

        message.Cc.AddRange( ccAddresses.Select( MailboxAddress.Parse ) );

        message.Subject = subject;
        message.Body = new TextPart(TextFormat.Html) { Text = bodyHtml };

        await using var client = new SmtpClient();
        await client.ConnectAsync(_mailHost, 587, SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(fromEmail, _credentials);
        await client.SendAsync(new SendRequest(message));
        await client.DisconnectAsync(true);
    }
}
