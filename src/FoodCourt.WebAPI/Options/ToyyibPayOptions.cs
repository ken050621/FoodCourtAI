namespace FoodCourt.WebAPI.Options
{
    public class ToyyibPayOptions
    {
        public const string SectionName = "ToyyibPay";
        public string BaseUrl { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string CategoryCode { get; set; } = string.Empty;
    }
}
