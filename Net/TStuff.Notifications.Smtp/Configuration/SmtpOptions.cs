namespace TStuff.Notifications.Smtp.Configuration
{
    public class SmtpOptions
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool UseSsl { get; set; } = true;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Host))
                throw new ArgumentException("SMTP Host is required", nameof(Host));

            if (Port <= 0 || Port > 65535)
                throw new ArgumentException("SMTP Port must be between 1 and 65535", nameof(Port));

            // Username and Password are optional (for local testing with Papercut-SMTP or MailHog)
            // If one is provided, both must be provided
            var hasUsername = !string.IsNullOrWhiteSpace(Username);
            var hasPassword = !string.IsNullOrWhiteSpace(Password);
            
            if (hasUsername != hasPassword)
                throw new ArgumentException("Both Username and Password must be provided, or neither", 
                    hasUsername ? nameof(Password) : nameof(Username));
        }
    }
}
