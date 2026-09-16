using System;

namespace FoodCourt.WebAPI.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public int TableId { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; } = "Pending";
        public string PaymentMethod { get; set; } = string.Empty;
        public string? ToyyibPayBillCode { get; set; }
        public DateTime CreatedAt { get; set; }
        
        // Navigation properties
        public Table? Table { get; set; }
        public int? CustomerId { get; set; }
        public SystemUser? Customer { get; set; }
        public ICollection<VendorOrder> VendorOrders { get; set; } = new List<VendorOrder>();
    }
}
