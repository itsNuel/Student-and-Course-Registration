using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using myproject.Data;
using myproject.Models;

namespace myproject.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProfileController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userId, out var id))
        {
            return Unauthorized();
        }

        var account = await _context.UserAccounts
            .Include(user => user.Profile)
            .FirstOrDefaultAsync(user => user.Id == id);

        if (account == null)
        {
            return NotFound();
        }

        if (account.Profile == null)
        {
            account.Profile = new UserProfile
            {
                UserAccountId = account.Id
            };

            await _context.SaveChangesAsync();
        }

        return View(account);
    }
}