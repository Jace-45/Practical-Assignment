using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Practical_Assignment.Models
{
    public class PasswordResetToken
    {
        [Key]
    public int Id { get; set; }

        [Required]
        public int MemberId { get; set; }

     [Required]
        public string Token { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

 public bool Used { get; set; } = false;

        [ForeignKey("MemberId")]
        public Member? Member { get; set; }
    }
}
