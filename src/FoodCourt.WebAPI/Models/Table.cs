namespace FoodCourt.WebAPI.Models
{
    public class Table
    {
        public int TableId { get; set; }
        public string TableNumber { get; set; } = string.Empty;
        public string? QRCodeImage { get; set; }
        
        // Navigation properties
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
