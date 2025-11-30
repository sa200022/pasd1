using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthSystem.Data;

[Table("users")]
public class User
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Column("username")]
    [Required]
    [StringLength(32)]
    public string Username { get; set; } = string.Empty;

    [Column("email")]
    [Required]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Column("display_name")]
    [StringLength(64)]
    public string? DisplayName { get; set; }

    [Column("phone_number")]
    [StringLength(32)]
    public string? PhoneNumber { get; set; }

    [Column("password_hash")]
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("password_salt")]
    [Required]
    public string PasswordSalt { get; set; } = string.Empty;

    [Column("status")]
    [Required]
    [StringLength(32)]
    public string Status { get; set; } = string.Empty;

    [Column("failed_login_count")]
    public int FailedLoginCount { get; set; }

    [Column("last_failed_login_at")]
    public DateTime? LastFailedLoginAt { get; set; }

    [Column("locked_until")]
    public DateTime? LockedUntil { get; set; }

    [Column("last_login_at")]
    public DateTime? LastLoginAt { get; set; }

    [Column("two_factor_enabled")]
    public bool TwoFactorEnabled { get; set; }

    [Column("two_factor_secret")]
    public string? TwoFactorSecret { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }
}
