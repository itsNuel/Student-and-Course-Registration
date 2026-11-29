using System.ComponentModel.DataAnnotations;

namespace myproject.Models;

public class UserProfile
{
    public int Id { get; set; }

    public int UserAccountId { get; set; }

    [StringLength(60)]
    public string? FirstName { get; set; }

    [StringLength(60)]
    public string? LastName { get; set; }

    [StringLength(500)]
    public string? Bio { get; set; }

    public UserAccount UserAccount { get; set; } = null!;
}