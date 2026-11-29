using System.ComponentModel.DataAnnotations;

namespace myproject.Models;

public class UserAccount
{
    public int Id { get; set; }

    [StringLength(30)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ProfilePicture { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [StringLength(30)]
    public string Role { get; set; } = "Student";

    [StringLength(200)]
    public string? GoogleSubject { get; set; }

    [StringLength(30)]
    public string? AuthenticationProvider { get; set; }

    public string? PasswordHash { get; set; }

    public UserProfile? Profile { get; set; }
}