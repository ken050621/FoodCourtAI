namespace FoodCourt.WebAPI.Services
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string SenderName { get; set; } = "FoodCourt AI";
        public string SenderEmail { get; set; } = "noreply@foodcourt.ai";
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool UseLocalFallback { get; set; } = true;
    }
}
