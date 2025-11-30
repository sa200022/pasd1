using System.ComponentModel.DataAnnotations;

namespace AuthSystem.Models;

public record ChangePasswordRequest(
    [Required] string OldPassword,
    [Required] string NewPassword,
    [Required][Compare(nameof(NewPassword))] string ConfirmNewPassword
);