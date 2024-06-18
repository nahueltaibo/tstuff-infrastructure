namespace TStuff.Model.Emails
{
    /// <summary>
    /// Base Email Model
    /// </summary>
    public class Email
    {
        public To To { get; set; }
        public From From { get; set; }
    }

    public class To
    {
        public string Email { get; set; }
        public string Name { get; set; }
    }

    public class From
    {
        public string Email { get; set; }

        public string Name { get; set; }

        public string? Address { get; set; }

        public string? City { get; set; }

        public string? ZipCode { get; set; }

        public string? State { get; set; }
    }
}
