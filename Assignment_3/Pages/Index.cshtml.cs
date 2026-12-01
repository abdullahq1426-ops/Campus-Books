using CampusBooks.Data;
using CampusBooks.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusBooks.Pages;

public class IndexModel : PageModel
{
    private readonly AppDb db;
    public List<Book> Books { get; set; } = new();
    public int VisitCount { get; set; }
    public IndexModel(AppDb db) { this.db = db; }

    public void OnGet()
    {
        Books = db.GetBooks();
        VisitCount = (HttpContext.Session.GetInt32("CatalogueVisits") ?? 0) + 1;
        HttpContext.Session.SetInt32("CatalogueVisits", VisitCount);
    }
}
