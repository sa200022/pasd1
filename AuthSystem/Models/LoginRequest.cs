using System.ComponentModel.DataAnnotations;

namespace AuthSystem.Models;

public record LoginRequest(
    [Required] string Identifier, // Username or Email
    [Required] string Password,
    bool RememberMe
);