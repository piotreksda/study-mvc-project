using Microsoft.AspNetCore.Identity.UI.Services;

namespace Mvc.Booker.Tests.Integration;

public class TestEmailSender : IEmailSender
{
    public Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        return Task.CompletedTask;
    }
}
