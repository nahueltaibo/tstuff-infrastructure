#nullable disable warnings
namespace TStuff.Notifications.Models
{
    public abstract class BaseEmail
    {
        public abstract string TemplateId { get; }

        public string To_Email { get; set; }

        public string To_Name { get; set; }

        public string? Sender_Email { get; set; }

        public string? Sender_Name { get; set; }

        public string? Sender_Address { get; set; }

        public string? Sender_City { get; set; }

        public string? Sender_ZipCode { get; set; }

        public string? Sender_State { get; set; }
    }
} 
