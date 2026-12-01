using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CampusBooks.Data;
using CampusBooks.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusBooks.Pages;

public class LoginModel : PageModel
{
    private readonly AppDb db;
    [BindProperty, Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
    [BindProperty, Required, MinLength(8), StringLength(128)]
    public string Password { get; set; } = "";
    [BindProperty] public bool RememberEmail { get; set; }
    public LoginModel(AppDb db) { this.db = db; }

    public void OnGet()
    {
        Email = Request.Cookies["CampusBooks.Email"] ?? "";
        RememberEmail = Email.Length > 0;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = db.FindUser(Email);
        var hasher = new PasswordHasher<AppUser>();
        if (user == null || hasher.VerifyHashedPassword(user, user.PasswordHash, Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "The email or password is incorrect.");
            return Page();
        }
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.FullName) };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        HttpContext.Session.SetInt32("CatalogueVisits", 0);
        if (RememberEmail)
            Response.Cookies.Append("CampusBooks.Email", user.Email, new CookieOptions {
                Expires = DateTimeOffset.UtcNow.AddDays(30), HttpOnly = true,
                Secure = Request.IsHttps, SameSite = SameSiteMode.Lax
            });
        else Response.Cookies.Delete("CampusBooks.Email");
        return RedirectToPage("/MyBooks");
    }
}
