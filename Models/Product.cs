using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeMenuApp.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Ürün adı zorunludur.")]
        [StringLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [Required]
        public int CategoryId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [StringLength(500)]
        public string? ImagePath { get; set; }

        public bool IsDeleted { get; set; } = false;
        
        
        public bool IsActive { get; set; } = true; 

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public int CreatorUserId { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category? Category { get; set; }

        [ForeignKey("CreatorUserId")]
        public virtual User? CreatorUser { get; set; }

        public virtual ICollection<ProductProperty> ProductProperties { get; set; } = new List<ProductProperty>();
    }
}