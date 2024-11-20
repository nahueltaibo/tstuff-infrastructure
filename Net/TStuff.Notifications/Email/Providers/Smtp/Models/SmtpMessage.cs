namespace TStuff.Notifications.Email.Providers.Smtp
{
    public class SmtpMessage
    {
        public SmtpMailAddress From { get; set; }
        public List<SmtpMailAddress> To { get; } = new();
        public List<SmtpMailAddress> Cc { get; } = new();
        public List<SmtpMailAddress> Bcc { get; } = new();
        public string Subject { get; set; }
        public string Body { get; set; }
        public bool IsBodyHtml { get; set; }
    }

    public class SmtpMailAddress
    {
        public string Email { get; set; }
        public string Name { get; set; }

        public SmtpMailAddress(string email, string name)
        {
            Email = email;
            Name = name;
        }
    }

    public class SmtpResponse
    {
        public bool IsSuccess { get; set; }
        public string ErrorMessage { get; set; }
    }
} 