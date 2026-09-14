namespace FoodCourt.WebAPI.Models
{
    public class MenuItem
    {
        public int MenuItemId { get; set; }
        public int VendorId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = "Main";
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; } = true;
        public int StockQuantity { get; set; } = 0;
        
        // Navigation properties
        public Vendor? Vendor { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<ModifierSection> ModifierSections { get; set; } = new List<ModifierSection>();
        
        public ICollection<AssociationRule> RulesAsAntecedent { get; set; } = new List<AssociationRule>();
        public ICollection<AssociationRule> RulesAsConsequent { get; set; } = new List<AssociationRule>();
    }
}
