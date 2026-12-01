using System.ComponentModel.DataAnnotations;
using CampusBooks.Data;
using CampusBooks.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusBooks.Pages;

public class SignupModel : PageModel
{
    private readonly AppDb db;
    [BindProperty, Required, StringLength(80)] public string FullName { get; set; } = "";
    [BindProperty, Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [BindProperty, Required, MinLength(8), StringLength(128)] public string Password { get; set; } = "";
    [BindProperty, Required, Compare(nameof(Password))] public string ConfirmPassword { get; set; } = "";
    public SignupModel(AppDb db) { this.db = db; }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid) return Page();
        var user = new AppUser { FullName = FullName, Email = Email };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, Password);
        if (!db.CreateUser(user))
        {
            ModelState.AddModelError("", "This email is already registered.");
            return Page();
        }
        TempData["Message"] = "Your account is ready. You can log in now.";
        return RedirectToPage("/Login");
    }
}
