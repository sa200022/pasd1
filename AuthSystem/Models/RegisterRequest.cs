using System.ComponentModel.DataAnnotations;

namespace AuthSystem.Models;

public record RegisterRequest(
    [Required] string Username,
    [Required][EmailAddress] string Email,
    [Required] string Password,
    [Required][Compare(nameof(Password))] string ConfirmPassword
);