namespace FoodCourt.WebAPI.Models
{
    public class Vendor
    {
        public int VendorId { get; set; }
        public int UserId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public SystemUser? SystemUser { get; set; }
        public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
        public ICollection<VendorOrder> VendorOrders { get; set; } = new List<VendorOrder>();
    }
}
