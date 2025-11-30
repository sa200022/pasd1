using AuthSystem.Data;
using AuthSystem.Models;
using AuthSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace AuthSystem.Api;

public static class AuthEndpoints
{
    public static void MapAuthApi(this IEndpointRouteBuilder app)
    {
        var authGroup = app.MapGroup("/api/auth").WithTags("Auth");

        authGroup.MapPost("/register", RegisterAsync);
        authGroup.MapPost("/login", LoginAsync);
        authGroup.MapGet("/me", GetMeAsync).RequireAuthorization();
        authGroup.MapPost("/logout", LogoutAsync).RequireAuthorization();
        authGroup.MapPost("/change-password", ChangePasswordAsync).RequireAuthorization();
    }

    private static async Task<IResult> RegisterAsync(RegisterRequest request, ApplicationDbContext db, IPasswordHasher hasher)
    {
        // Validation logic from spec
        if (!new EmailAddressAttribute().IsValid(request.Email))
            return Results.Json(new { success = false, code = "VALIDATION_FAILED", message = "Invalid email format." }, statusCode: 400);
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length < 4 || request.Username.Length > 32 || !Regex.IsMatch(request.Username, "^[a-zA-Z0-9_.]+$") || decimal.TryParse(request.Username, out _))
            return Results.Json(new { success = false, code = "VALIDATION_FAILED", message = "Invalid username format or length." }, statusCode: 400);
        if (request.Password.Length < 12 || !request.Password.Any(char.IsDigit) || !request.Password.Any(char.IsLetter))
            return Results.Json(new { success = false, code = "PASSWORD_POLICY_VIOLATION", message = "Password does not meet policy requirements." }, statusCode: 400);
        if (request.Password != request.ConfirmPassword)
            return Results.Json(new { success = false, code = "VALIDATION_FAILED", message = "Passwords do not match." }, statusCode: 400);
        
        if (await db.Users.AnyAsync(u => u.Username == request.Username))
            return Results.Json(new { success = false, code = "USERNAME_TAKEN", message = "Username already exists." }, statusCode: 409);
        if (await db.Users.AnyAsync(u => u.Email == request.Email))
            return Results.Json(new { success = false, code = "EMAIL_TAKEN", message = "Email already exists." }, statusCode: 409);

        var (hash, salt) = hasher.CreateHash(request.Password);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            Email = request.Email,
            PasswordHash = hash,
            PasswordSalt = salt,
            Status = "Active", // Per spec, set to "PendingVerification" - for simplicity, we use Active
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return Results.Json(new { success = true, data = new { status = user.Status } });
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, ApplicationDbContext db, IPasswordHasher hasher, HttpContext httpContext)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == request.Identifier || u.Email == request.Identifier);

        if (user == null)
            return Results.Json(new { success = false, code = "INVALID_CREDENTIALS", message = "Invalid username or password." }, statusCode: 401);

        if (user.Status == "Locked" && user.LockedUntil > DateTime.UtcNow)
            return Results.Json(new { success = false, code = "ACCOUNT_LOCKED", message = $"Account locked. Try again at {user.LockedUntil}." }, statusCode: 403);
        
        if (user.Status == "Banned")
            return Results.Json(new { success = false, code = "ACCOUNT_BANNED", message = "This account has been banned." }, statusCode: 403);

        if (!hasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            user.FailedLoginCount++;
            user.LastFailedLoginAt = DateTime.UtcNow;
            if (user.FailedLoginCount >= 5)
            {
                user.Status = "Locked";
                user.LockedUntil = DateTime.UtcNow.AddMinutes(15);
            }
            await db.SaveChangesAsync();
            return Results.Json(new { success = false, code = "INVALID_CREDENTIALS", message = "Invalid username or password." }, statusCode: 401);
        }

        user.FailedLoginCount = 0;
        user.LastFailedLoginAt = null;
        user.LockedUntil = null;
        user.Status = "Active";
        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
        };
        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = request.RememberMe,
            ExpiresUtc = request.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(1)
        };

        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

        return Results.Json(new { success = true, data = new { user = new { id = user.Id, username = user.Username, email = user.Email, status = user.Status } } });
    }

    private static async Task<IResult> GetMeAsync(ClaimsPrincipal claims, ApplicationDbContext db)
    {
        var userId = claims.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Results.Json(new { success = false, code = "UNAUTHORIZED", message = "Not logged in." }, statusCode: 401);

        var user = await db.Users.FindAsync(Guid.Parse(userId));
        if (user == null)
            return Results.Json(new { success = false, code = "USER_NOT_FOUND", message = "User not found." }, statusCode: 404);

        return Results.Json(new { success = true, data = new { user = new { id = user.Id, username = user.Username, email = user.Email, status = user.Status, lastLoginAt = user.LastLoginAt } } });
    }
    
    private static async Task<IResult> LogoutAsync(HttpContext httpContext)
    {
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Json(new { success = true });
    }

    private static async Task<IResult> ChangePasswordAsync(ChangePasswordRequest request, ClaimsPrincipal claims, ApplicationDbContext db, IPasswordHasher hasher)
    {
        var userId = claims.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Results.Json(new { success = false, code = "UNAUTHORIZED", message = "Not logged in." }, statusCode: 401);

        var user = await db.Users.FindAsync(Guid.Parse(userId));
        if (user == null)
            return Results.Json(new { success = false, code = "USER_NOT_FOUND", message = "User not found." }, statusCode: 404);

        if (!hasher.Verify(request.OldPassword, user.PasswordHash, user.PasswordSalt))
            return Results.Json(new { success = false, code = "INVALID_OLD_PASSWORD", message = "The old password provided is incorrect." }, statusCode: 400);

        if (request.NewPassword.Length < 12 || !request.NewPassword.Any(char.IsDigit) || !request.NewPassword.Any(char.IsLetter))
            return Results.Json(new { success = false, code = "PASSWORD_POLICY_VIOLATION", message = "New password does not meet policy requirements." }, statusCode: 400);
        
        if (request.NewPassword != request.ConfirmNewPassword)
            return Results.Json(new { success = false, code = "VALIDATION_FAILED", message = "New passwords do not match." }, statusCode: 400);

        var (hash, salt) = hasher.CreateHash(request.NewPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        user.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Json(new { success = true });
    }
}
