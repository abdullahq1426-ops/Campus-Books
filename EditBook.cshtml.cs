using System.Security.Claims;
using CampusBooks.Data;
using CampusBooks.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusBooks.Pages;

[Authorize]
public class EditBookModel : PageModel
{
    private readonly AppDb db;
    public int? Id { get; set; }
    [BindProperty] public Book Book { get; set; } = new();
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public EditBookModel(AppDb db) { this.db = db; }

    public IActionResult OnGet(int? id)
    {
        Id = id;
        if (id.HasValue)
        {
            var book = db.GetBook(id.Value, UserId);
            if (book == null) return NotFound();
            Book = book;
        }
        return Page();
    }

    public IActionResult OnPost(int? id)
    {
        Id = id;
        if (Book.Price != decimal.Round(Book.Price, 2))
            ModelState.AddModelError("Book.Price", "Use no more than two decimal places.");
        if (!ModelState.IsValid) return Page();
        if (!db.SaveBook(Book, UserId, id)) return NotFound();
        TempData["Message"] = id.HasValue ? "The book was updated." : "The book was added.";
        return RedirectToPage("/MyBooks");
    }
}
