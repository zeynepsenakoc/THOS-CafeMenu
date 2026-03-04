using System.ComponentModel.DataAnnotations;

namespace CafeMenuApp.Models
{
    public class Cafe
    {
        [Key]
        public int CafeId { get; set; }

        [Required(ErrorMessage = "Cafe adı zorunludur.")]
        [StringLength(200)]
        public string CafeName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? LogoPath { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }
}