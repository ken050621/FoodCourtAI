using System.Text.Json.Serialization;

namespace FoodCourt.WebAPI.Models
{
    public class ModifierSection
    {
        public int Id { get; set; }
        public int MenuItemId { get; set; }
        public string Name { get; set; } = string.Empty;

        [JsonIgnore]
        public MenuItem? MenuItem { get; set; }

        public ICollection<ModifierOption> Options { get; set; } = new List<ModifierOption>();
    }
}
