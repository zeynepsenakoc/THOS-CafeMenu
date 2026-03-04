using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeMenuApp.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string Surname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public byte[] HashPassword { get; set; } = Array.Empty<byte>();

        [Required]
        public Guid SaltPassword { get; set; }

        [Required]
        public int CafeId { get; set; }

        public bool IsOwner { get; set; } = false;

        [ForeignKey("CafeId")]
        public virtual Cafe? Cafe { get; set; }
    }
}