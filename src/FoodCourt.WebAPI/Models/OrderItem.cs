namespace FoodCourt.WebAPI.Models
{
    public class OrderItem
    {
        public int OrderItemId { get; set; }
        public int VendorOrderId { get; set; }
        public int MenuItemId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
        public string? Notes { get; set; }
        public string? Customizations { get; set; }
        
        // Navigation properties
        public VendorOrder? VendorOrder { get; set; }
        public MenuItem? MenuItem { get; set; }
    }
}
