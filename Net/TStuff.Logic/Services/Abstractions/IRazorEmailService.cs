namespace TStuff.Logic.Services.Abstractions
{
    public interface IRazorEmailService
    {
        Task SendEmailAsync(string fromEmail, string toEmail, string subject, string htmlContent);
        Task SendTemplatedEmailAsync<T>(string fromEmail, string toEmail, string subject, string template, T model);
    }
}
