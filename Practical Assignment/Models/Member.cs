using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Practical_Assignment.Models
{
    public class Member
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string CreditCardNo { get; set; } = string.Empty; // Encrypted

  [Required]
        [StringLength(10)]
   public string Gender { get; set; } = string.Empty;

[Required]
        [StringLength(20)]
        public string MobileNo { get; set; } = string.Empty;

[Required]
        [StringLength(500)]
        public string DeliveryAddress { get; set; } = string.Empty;

        [Required]
  [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

[Required]
        public string PasswordHash { get; set; } = string.Empty;

  public string? PhotoPath { get; set; }

        [StringLength(2000)]
public string? AboutMe { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Session tracking
        public string? SessionId { get; set; }

     // Account lockout
        public int FailedLoginAttempts { get; set; } = 0;
        public DateTime? LockoutEnd { get; set; }

        // Password history & age
        public string? PasswordHistory { get; set; } // JSON array of previous password hashes (max 2)
        public DateTime PasswordLastChanged { get; set; } = DateTime.UtcNow;
   public int MinPasswordAgeMinutes { get; set; } = 1;   // Cannot change within 1 min
        public int MaxPasswordAgeMinutes { get; set; } = 43200; // Must change after 30 days

    // 2FA
   public bool TwoFactorEnabled { get; set; } = false;
   public string? TwoFactorSecret { get; set; }

  // Navigation
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
 public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
    }
}
