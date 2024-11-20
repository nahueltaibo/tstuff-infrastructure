namespace TStuff.Notifications.Models
{
    /// <summary>
    /// Base Email Model
    /// </summary>
    public class Email
    {
        public MailBox From { get; set; }

        public IList<MailBox> To { get; set; }

        public IList<MailBox> Cc { get; set; }

        public IList<MailBox> Bcc { get; set; }

        public string Subject { get; set; }

        public string Body { get; set; }

        public bool IsHtml { get; set; }
    }

    public class MailBox
    {
        public string Name { get; set; }

        public string Email { get; set; }
    }
} 