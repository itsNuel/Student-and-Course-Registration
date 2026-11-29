using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using myproject.Data;
using Microsoft.AspNetCore.Mvc;
using myproject.Models;

namespace myproject.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PasswordHasher<UserAccount> _passwordHasher = new();

    public AccountController(ApplicationDbContext context)
    {
        _context = context;
    }


    [HttpGet]
    [AllowAnonymous]
    public IActionResult SignUp()
    {
        return View();
    }



    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SignUp(SignUpViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string username = model.Username.Trim();
        string email = model.Email.Trim();

        bool usernameExists = await _context.UserAccounts
            .AnyAsync(user => user.Username == username);

        if (usernameExists)
        {
            ModelState.AddModelError(
                nameof(model.Username),
                "This username is already registered.");
            return View(model);
        }

        bool emailExists = await _context.UserAccounts
            .AnyAsync(user => user.Email == email);

        if (emailExists)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "This email address is already registered.");
            return View(model);
        }

        var user = new UserAccount
        {
            Username = username,
            Email = email,
            FullName = username,
            AuthenticationProvider = "Local"
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

        _context.UserAccounts.Add(user);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Your account has been created. Please log in.";

        return RedirectToAction(nameof(Login));
    }


    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }



    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string username = model.Username.Trim();

        var user = await _context.UserAccounts
            .FirstOrDefaultAsync(account => account.Username == username);

        if (user == null ||
            user.PasswordHash == null ||
            _passwordHasher.VerifyHashedPassword(
                user, user.PasswordHash, model.Password)
            == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.Role, user.Role)
    };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);



        await HttpContext.SignInAsync(
     CookieAuthenticationDefaults.AuthenticationScheme,
     principal,
     new AuthenticationProperties
     {
         IsPersistent = model.RememberMe,
         ExpiresUtc = model.RememberMe
             ? DateTimeOffset.UtcNow.AddDays(14)
             : null
     });



        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult GoogleLogin(string? returnUrl = null)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action(
                nameof(GoogleCallback),
                "Account",
                new { returnUrl })
        };

        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleCallback(string? returnUrl = null)
    {
        var externalResult = await HttpContext.AuthenticateAsync("External");

        if (!externalResult.Succeeded || externalResult.Principal is null)
        {
            await HttpContext.SignOutAsync("External");
            TempData["ErrorMessage"] = "Google sign-in could not be completed. Please try again.";
            return RedirectToAction(nameof(Login));
        }

        var externalUser = externalResult.Principal;
        string? googleSubject = externalUser.FindFirstValue(ClaimTypes.NameIdentifier);
        string? emailClaim = externalUser.FindFirstValue(ClaimTypes.Email);
        bool emailVerified = bool.TryParse(
            externalUser.FindFirstValue("email_verified"),
            out bool verified) && verified;

        if (string.IsNullOrWhiteSpace(googleSubject) ||
            string.IsNullOrWhiteSpace(emailClaim) ||
            !emailVerified)
        {
            await HttpContext.SignOutAsync("External");
            TempData["ErrorMessage"] =
                "Google did not provide a verified email address. Please try another sign-in method.";
            return RedirectToAction(nameof(Login));
        }

        string email = emailClaim.Trim().ToLowerInvariant();
        if (email.Length > 150)
        {
            await HttpContext.SignOutAsync("External");
            TempData["ErrorMessage"] =
                "The email address from Google is too long for this account.";
            return RedirectToAction(nameof(Login));
        }

        var user = await _context.UserAccounts
            .FirstOrDefaultAsync(account => account.GoogleSubject == googleSubject);

        if (user is null)
        {
            bool emailAlreadyUsed = await _context.UserAccounts
                .AnyAsync(account => account.Email.ToLower() == email);

            if (emailAlreadyUsed)
            {
                await HttpContext.SignOutAsync("External");
                TempData["ErrorMessage"] =
                    "This email already has an account. Please use its existing sign-in method.";
                return RedirectToAction(nameof(Login));
            }

            string fullName = externalUser.FindFirstValue(ClaimTypes.Name) ?? email;
            if (fullName.Length > 150)
            {
                fullName = fullName[..150];
            }

            string? picture = externalUser.FindFirstValue("picture");
            if (picture?.Length > 500)
            {
                picture = null;
            }

            user = new UserAccount
            {
                Username = await CreateGoogleUsernameAsync(email),
                Email = email,
                FullName = fullName,
                ProfilePicture = picture,
                GoogleSubject = googleSubject,
                AuthenticationProvider = "Google",
                Role = "Student",
                Profile = new UserProfile
                {
                    FirstName = LimitLength(
                        externalUser.FindFirstValue(ClaimTypes.GivenName), 60),
                    LastName = LimitLength(
                        externalUser.FindFirstValue(ClaimTypes.Surname), 60)
                }
            };

            _context.UserAccounts.Add(user);
            await _context.SaveChangesAsync();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        await HttpContext.SignOutAsync("External");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    private async Task<string> CreateGoogleUsernameAsync(string email)
    {
        string localPart = email.Split('@')[0];
        string baseName = new(localPart.Where(char.IsLetterOrDigit).Take(24).ToArray());
        if (string.IsNullOrEmpty(baseName))
        {
            baseName = "googleuser";
        }

        string username = baseName;
        int suffix = 1;
        while (await _context.UserAccounts.AnyAsync(
                   account => account.Username == username))
        {
            string suffixText = suffix.ToString();
            int baseLength = Math.Max(1, 30 - suffixText.Length);
            username = $"{baseName[..Math.Min(baseName.Length, baseLength)]}{suffixText}";
            suffix++;
        }

        return username;
    }

    private static string? LimitLength(string? value, int maxLength) =>
        value is { Length: > 0 } && value.Length > maxLength
            ? value[..maxLength]
            : value;


    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction(nameof(Login));
    }


    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}