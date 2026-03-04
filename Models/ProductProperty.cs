using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeMenuApp.Models
{
    public class ProductProperty
    {
        [Key]
        public int ProductPropertyId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int PropertyId { get; set; }

        // Navigation Properties
        [ForeignKey("ProductId")]
        public virtual Product? Product { get; set; }

        [ForeignKey("PropertyId")]
        public virtual Property? Property { get; set; }
    }
}