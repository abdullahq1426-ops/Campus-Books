using System.Security.Claims;
using CampusBooks.Data;
using CampusBooks.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusBooks.Pages;

[Authorize]
public class MyBooksModel : PageModel
{
    private readonly AppDb db;
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Sort { get; set; }
    public List<Book> Books { get; set; } = new();
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public MyBooksModel(AppDb db) { this.db = db; }

    public void OnGet() { Books = db.GetBooks(UserId, Search, Sort); }

    public IActionResult OnPostDelete(int id)
    {
        if (!db.DeleteBook(id, UserId)) return NotFound();
        TempData["Message"] = "The book was deleted.";
        return RedirectToPage();
    }
}
