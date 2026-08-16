using System;

namespace FoodCourt.WebAPI.Models
{
    public class AssociationRule
    {
        public int RuleId { get; set; }
        public int AntecedentItemId { get; set; }
        public int ConsequentItemId { get; set; }
        public decimal Support { get; set; }
        public decimal Confidence { get; set; }
        public decimal Lift { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        // Navigation properties
        public MenuItem? AntecedentItem { get; set; }
        public MenuItem? ConsequentItem { get; set; }
    }
}
