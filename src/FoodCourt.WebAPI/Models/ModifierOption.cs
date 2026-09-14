using System.Text.Json.Serialization;

namespace FoodCourt.WebAPI.Models
{
    public class ModifierOption
    {
        public int Id { get; set; }
        public int ModifierSectionId { get; set; }
        public string Name { get; set; } = string.Empty;

        [JsonIgnore]
        public ModifierSection? Section { get; set; }
    }
}
