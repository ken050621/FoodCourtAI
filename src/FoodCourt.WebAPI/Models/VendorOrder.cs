namespace FoodCourt.WebAPI.Models
{
    public class VendorOrder
    {
        public int VendorOrderId { get; set; }
        public int OrderId { get; set; }
        public int VendorId { get; set; }
        public decimal VendorTotal { get; set; }
        public string Status { get; set; } = "Pending"; // Only Pending, Preparing, Ready
        
        // Navigation properties
        public Order? Order { get; set; }
        public Vendor? Vendor { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
