using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeMenuApp.Models
{
    public class Property
    {
        [Key]
        public int PropertyId { get; set; }

        [Required(ErrorMessage = "Özellik anahtarı zorunludur.")]
        [StringLength(100)]
        public string Key { get; set; } = string.Empty;

        [Required(ErrorMessage = "Özellik değeri zorunludur.")]
        [StringLength(200)]
        public string Value { get; set; } = string.Empty;

        public int CreatorUserId { get; set; } = 1;

        [ForeignKey("CreatorUserId")]
        public virtual User? CreatorUser { get; set; }

        public virtual ICollection<ProductProperty> ProductProperties { get; set; } = new List<ProductProperty>();
    }
}