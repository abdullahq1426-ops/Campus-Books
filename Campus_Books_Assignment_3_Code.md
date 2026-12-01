# Campus Books Assignment 3 source

## CampusBooks.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.15" />
    <Content Include="database.sql" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

## Data/AppDb.cs

```csharp
using CampusBooks.Models;
using Microsoft.Data.Sqlite;

namespace CampusBooks.Data;

public class AppDb
{
    private readonly string connectionString;
    private readonly string schemaPath;

    public AppDb(IWebHostEnvironment environment, IConfiguration configuration)
    {
        string path = configuration["DatabasePath"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "campus-books.db");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString();
        schemaPath = Path.Combine(environment.ContentRootPath, "database.sql");
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = File.ReadAllText(schemaPath);
        command.ExecuteNonQuery();
    }

    private static Book ReadBook(SqliteDataReader row)
    {
        return new Book {
            Id = row.GetInt32(0),
            OwnerId = row.IsDBNull(1) ? null : row.GetInt32(1),
            Title = row.GetString(2), Course = row.GetString(3),
            Condition = row.GetString(4), Price = row.GetInt32(5) / 100m,
            Cover = row.GetString(6)
        };
    }

    public List<Book> GetBooks(int ownerId = 0, string? search = null)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT Id, OwnerId, Title, Course, Condition, PriceHalalas, Cover
            FROM Books WHERE ($owner = 0 OR OwnerId = $owner)
            AND (Title LIKE $search OR Course LIKE $search) ORDER BY Id";
        command.Parameters.AddWithValue("$owner", ownerId);
        command.Parameters.AddWithValue("$search", "%" + (search ?? "").Trim() + "%");
        using var rows = command.ExecuteReader();
        var books = new List<Book>();
        while (rows.Read()) books.Add(ReadBook(rows));
        return books;
    }

    public Book? GetBook(int id, int ownerId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT Id, OwnerId, Title, Course, Condition, PriceHalalas, Cover
            FROM Books WHERE Id = $id AND OwnerId = $owner";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$owner", ownerId);
        using var row = command.ExecuteReader();
        return row.Read() ? ReadBook(row) : null;
    }

    public bool SaveBook(Book book, int ownerId, int? id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = id.HasValue
            ? @"UPDATE Books SET Title=$title, Course=$course, Condition=$condition,
                PriceHalalas=$price, Cover=$cover WHERE Id=$id AND OwnerId=$owner"
            : @"INSERT INTO Books (OwnerId, Title, Course, Condition, PriceHalalas, Cover)
                VALUES ($owner, $title, $course, $condition, $price, $cover)";
        command.Parameters.AddWithValue("$owner", ownerId);
        command.Parameters.AddWithValue("$title", book.Title.Trim());
        command.Parameters.AddWithValue("$course", book.Course.Trim());
        command.Parameters.AddWithValue("$condition", book.Condition);
        command.Parameters.AddWithValue("$price", (int)(book.Price * 100));
        command.Parameters.AddWithValue("$cover", book.Cover);
        if (id.HasValue) command.Parameters.AddWithValue("$id", id.Value);
        return command.ExecuteNonQuery() == 1;
    }

    public bool DeleteBook(int id, int ownerId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Books WHERE Id=$id AND OwnerId=$owner";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$owner", ownerId);
        return command.ExecuteNonQuery() == 1;
    }

    public bool CreateUser(AppUser user)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Users (FullName, Email, PasswordHash) VALUES ($name, $email, $hash)";
        command.Parameters.AddWithValue("$name", user.FullName.Trim());
        command.Parameters.AddWithValue("$email", user.Email.Trim().ToLowerInvariant());
        command.Parameters.AddWithValue("$hash", user.PasswordHash);
        try { command.ExecuteNonQuery(); return true; }
        catch (SqliteException error) when (error.SqliteErrorCode == 19) { return false; }
    }

    public AppUser? FindUser(string email)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, FullName, Email, PasswordHash FROM Users WHERE Email=$email";
        command.Parameters.AddWithValue("$email", email.Trim().ToLowerInvariant());
        using var row = command.ExecuteReader();
        if (!row.Read()) return null;
        return new AppUser { Id=row.GetInt32(0), FullName=row.GetString(1), Email=row.GetString(2), PasswordHash=row.GetString(3) };
    }
}
```

## Models/AppUser.cs

```csharp
namespace CampusBooks.Models;

public class AppUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
```

## Models/Book.cs

```csharp
using System.ComponentModel.DataAnnotations;

namespace CampusBooks.Models;

public class Book
{
    public int Id { get; set; }
    public int? OwnerId { get; set; }
    [Required, StringLength(100)]
    public string Title { get; set; } = "";
    [Required, StringLength(50)]
    public string Course { get; set; } = "";
    [Required, RegularExpression("^(Like new|Good|Fair)$")]
    public string Condition { get; set; } = "Good";
    [Range(typeof(decimal), "0.01", "10000.00")]
    public decimal Price { get; set; }
    [Required, RegularExpression("^(web-design|html-css|java-programming|database|systems-analysis)$")]
    public string Cover { get; set; } = "web-design";
    public string Description => Title + " is a used textbook for " + Course + ". Check the edition before choosing a copy.";
}
```

## Pages/About.cshtml

```html
@page
@{ ViewData["Title"] = "About Us"; }
<article class="card">
      <h1>About Campus Books</h1>
      <p>Students often have textbooks left over after a course. Other students
         need those same books for the next semester.</p>
      <p>Campus Books collects used book listings in one place. Each listing
         shows the course, price and condition, so students can compare books
         before choosing one.</p>
      <p>For example, a student taking CPIS 358 can check the catalogue for
         related books and compare their prices instead of checking
         several class messages.</p>
      <p><a href="#steps">How to find a book</a> |
         <a href="#book-tips">Book checklist</a></p>
    </article>
    <section class="card" id="steps">
      <h2>How it works</h2>
      <ol>
        <li>Find your course in the catalogue.</li>
        <li>Choose a book and check its details.</li>
        <li>Compare its price and condition with the other copies.</li>
      </ol>
      <a class="button" href="@Url.Page("/Index")#catalog">View the catalogue</a>
    </section>
    <section class="card" id="book-tips">
      <h2>Before choosing a book</h2>
      <ul>
        <li>Check that the title and edition match your instructor's request.</li>
        <li>Make sure the book is suitable for your course.</li>
        <li>Ask about missing pages, notes or damage.</li>
        <li>Compare the price with other available copies.</li>
      </ul>
      <p>The catalogue starts with five sample listings. Registered students can add their own books from My Books.</p>
      <a href="#steps">Back to the steps</a>
    </section>
```

## Pages/EditBook.cshtml

```html
@page "{id:int?}"
@model EditBookModel
@{ ViewData["Title"] = Model.Id.HasValue ? "Edit Book" : "Add Book"; }
<section class="card book-form">
  <h1>@ViewData["Title"]</h1>
  <form method="post">
    <div asp-validation-summary="All" class="error" role="alert"></div>
    <label asp-for="Book.Title">Book title</label>
    <input asp-for="Book.Title" maxlength="100" required>
    <label asp-for="Book.Course">Course</label>
    <input asp-for="Book.Course" maxlength="50" required>
    <label asp-for="Book.Condition">Condition</label>
    <select asp-for="Book.Condition"><option>Like new</option><option>Good</option><option>Fair</option></select>
    <label asp-for="Book.Price">Price in SAR</label>
    <input asp-for="Book.Price" type="number" min="0.01" max="10000" step="0.01" required>
    <label asp-for="Book.Cover">Cover</label>
    <select asp-for="Book.Cover">
      <option value="web-design">Web design</option><option value="html-css">HTML and CSS</option>
      <option value="java-programming">Java</option><option value="database">Database</option>
      <option value="systems-analysis">Systems analysis</option>
    </select>
    <p class="note">Choose one of the sample cover images.</p>
    <button type="submit">Save book</button> <a asp-page="/MyBooks">Cancel</a>
  </form>
</section>
```

## Pages/EditBook.cshtml.cs

```csharp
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
```

## Pages/Error.cshtml

```html
@page
@{ ViewData["Title"] = "Error"; }
<section class="card">
  <h1>Something went wrong</h1>
  <p>Please return to the home page and try again.</p>
  <a asp-page="/Index">Home</a>
</section>
```

## Pages/Index.cshtml

```html
@page
@model IndexModel
@{ ViewData["Title"] = "Home"; }
@section Styles {
  <style>.intro { background-color: #eaf2e9; }</style>
}
<article class="card intro">
      <h1>Welcome to <span style="color: #246551;">Campus Books</span></h1>
      <p>Find used textbooks from other students and compare prices before buying.</p>
      <ul>
        <li>Search for books by course.</li>
        <li>Check the price and condition of each copy.</li>
        <li>Make a short reading list.</li>
      </ul>
      <a class="button" href="#catalog">Browse books</a>
    </article>

    <section id="catalog">
      <h2>Book catalogue</h2>
      <p class="note">Catalogue visits in this session: @Model.VisitCount.</p>
      <p>Choose a title in the table to see the cover and description.</p>
      <div class="book-layout">
        <div class="card catalogue">
          <form id="catalog-filters" class="filters" role="search">
            <label for="book-search">Search
              <input type="search" id="book-search" placeholder="Book title or course">
            </label>
            <label for="course-filter">Course
              <select id="course-filter">
                <option value="">All courses</option>
                @foreach (var course in Model.Books.Select(book => book.Course).Distinct())
                {
                  <option>@course</option>
                }
              </select>
            </label>
            <button type="button" id="reset-filters">Clear</button>
          </form>
          <p id="result-count" role="status">5 books found.</p>
          <div class="table-scroll">
            <table>
              <caption>Used books</caption>
              <thead>
                <tr><th scope="col">Title</th><th scope="col">Course</th>
                  <th scope="col">Condition</th><th scope="col">Price</th></tr>
              </thead>
              <tbody>
                @foreach (var book in Model.Books)
                {
                  <tr class="book-row">
                    <th scope="row"><button type="button" class="book-choice"
                      data-cover="@Url.Content("~/assets/" + book.Cover + ".svg")" data-accent="#246551"
                      data-summary="@book.Description">@book.Title</button></th>
                    <td>@book.Course</td><td>@book.Condition</td>
                    <td>@book.Price.ToString("0.00", CultureInfo.InvariantCulture) SAR</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>

        <article class="card preview" id="book-preview">
          <h3 id="preview-title">Web Design Basics</h3>
          <img id="preview-cover" src="assets/web-design.svg" alt="Cover of Web Design Basics"
               width="100" height="132">
          <p id="preview-description">A practical introduction to layouts, page structure, and responsive design.</p>
          <p><span id="preview-course">CPIS 358</span> &middot;
             <span id="preview-condition">Like new</span></p>
          <p><strong id="preview-price">45 SAR</strong></p>
          <button type="button" id="save-book">Add to reading list</button>
        </article>
      </div>
    </section>

    <section class="card" id="reading-section">
      <h2>Reading list</h2>
      <p id="reading-empty">Choose a book and add it to your list.</p>
      <ul id="reading-list"></ul>
      <p id="reading-summary" role="status">0 books selected. Total: 0 SAR.</p>
      <button type="button" id="clear-reading-list" disabled>Clear reading list</button>
    </section>
@section Scripts {
  <script>document.getElementById("site-year").textContent = new Date().getFullYear();</script>
}
```

## Pages/Index.cshtml.cs

```csharp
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
```

## Pages/Login.cshtml

```html
@page
@model LoginModel
@{ ViewData["Title"] = "Log In"; }
<section class="card account-card">
  <h1>Log In</h1>
  <p>Log in to add and manage your book listings.</p>
  <form method="post" class="account-form" id="login-form" novalidate>
    <div asp-validation-summary="All" class="error" role="alert"></div>
    <label asp-for="Email">Email address</label>
    <input asp-for="Email" type="email" autocomplete="username" required>
    <label asp-for="Password">Password (at least 8 characters)</label>
    <input asp-for="Password" type="password" autocomplete="current-password" minlength="8" required>
    <label class="check-label"><input asp-for="RememberEmail"> Remember my email</label>
    <button type="submit">Log In</button>
    <p class="form-status" role="status"></p>
  </form>
  <p>New here? <a asp-page="/Signup">Sign up</a>.</p>
</section>
```

## Pages/Login.cshtml.cs

```csharp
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
```

## Pages/Logout.cshtml

```html
@page
@model LogoutModel
```

## Pages/Logout.cshtml.cs

```csharp
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusBooks.Pages;

public class LogoutModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        Response.Cookies.Delete("CampusBooks.Session");
        return RedirectToPage("/Index");
    }
}
```

## Pages/MyBooks.cshtml

```html
@page
@model MyBooksModel
@{ ViewData["Title"] = "My Books"; }
<section class="card">
  <h1>My Books</h1>
  <p>Welcome, @User.Identity?.Name. You can edit or remove the listings you added.</p>
  <a class="button" asp-page="/EditBook">Add a book</a>
  <form method="get" class="manage-tools" role="search">
    <label for="my-search">Search my books</label>
    <input id="my-search" asp-for="Search" placeholder="Title or course">
    <button type="submit">Search</button>
    <a asp-page="/MyBooks">Show all</a>
  </form>
  <p role="status">@Model.Books.Count listing(s) found.</p>
  @if (Model.Books.Count == 0)
  {
    <p>No matching listings. Add a book or change the search.</p>
  }
  else
  {
    <div class="table-scroll">
      <table>
        <caption>Your book listings</caption>
        <thead><tr><th>Title</th><th>Course</th><th>Condition</th><th>Price</th><th>Actions</th></tr></thead>
        <tbody>
          @foreach (var book in Model.Books)
          {
            <tr>
              <th scope="row">@book.Title</th><td>@book.Course</td><td>@book.Condition</td>
              <td>@book.Price.ToString("0.00", CultureInfo.InvariantCulture) SAR</td>
              <td><div class="actions">
                <a asp-page="/EditBook" asp-route-id="@book.Id">Edit</a>
                <form method="post" asp-page-handler="Delete" asp-route-id="@book.Id">
                  <button type="submit" class="danger" onclick="return confirm('Delete this book?');">Delete</button>
                </form>
              </div></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  }
</section>
```

## Pages/MyBooks.cshtml.cs

```csharp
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
    public List<Book> Books { get; set; } = new();
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public MyBooksModel(AppDb db) { this.db = db; }

    public void OnGet() { Books = db.GetBooks(UserId, Search); }

    public IActionResult OnPostDelete(int id)
    {
        if (!db.DeleteBook(id, UserId)) return NotFound();
        TempData["Message"] = "The book was deleted.";
        return RedirectToPage();
    }
}
```

## Pages/Shared/_Layout.cshtml

```html
@{
    string currentPage = ViewContext.RouteData.Values["page"]?.ToString() ?? "";
}
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>@ViewData["Title"] | Campus Books</title>
  <link rel="stylesheet" href="~/styles.css">
  <script src="~/script.js" defer></script>
  @await RenderSectionAsync("Styles", required: false)
</head>
<body>
  <header class="site-header">
    <div class="container header-content">
      <img src="~/assets/campus-books.svg" class="logo" width="220" height="42"
           usemap="#campus-map" alt="Campus Books">
      <map name="campus-map" id="campus-map">
        <area shape="rect" coords="0,0,220,42" href="@Url.Page("/About")" alt="About Campus Books">
      </map>
      <nav class="menu" aria-label="Main navigation">
        <a asp-page="/Index" aria-current="@(currentPage == "/Index" ? "page" : null)">Home</a>
        <a asp-page="/About" aria-current="@(currentPage == "/About" ? "page" : null)">About Us</a>
        <a asp-page="/MyBooks" aria-current="@(currentPage == "/MyBooks" ? "page" : null)">My Books</a>
        @if (User.Identity?.IsAuthenticated == true)
        {
          <form method="post" asp-page="/Logout"><button type="submit">Log Out</button></form>
        }
        else
        {
          <a asp-page="/Login" aria-current="@(currentPage == "/Login" ? "page" : null)">Log In</a>
          <a asp-page="/Signup" aria-current="@(currentPage == "/Signup" ? "page" : null)">Sign Up</a>
        }
      </nav>
    </div>
  </header>
  <main class="container">
    @if (TempData["Message"] is string message)
    {
      <p class="form-status success" role="status">@message</p>
    }
    @RenderBody()
  </main>
  <footer><p>Campus Books &middot; <span id="site-year">@DateTime.Now.Year</span></p></footer>
  @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

## Pages/Signup.cshtml

```html
@page
@model SignupModel
@{ ViewData["Title"] = "Sign Up"; }
<section class="card account-card">
  <h1>Sign Up</h1>
  <p>Create an account to list your used textbooks.</p>
  <form method="post" class="account-form" id="signup-form" novalidate>
    <div asp-validation-summary="All" class="error" role="alert"></div>
    <label asp-for="FullName">Full name</label>
    <input asp-for="FullName" autocomplete="name" maxlength="80" required>
    <label asp-for="Email">Email address</label>
    <input asp-for="Email" type="email" autocomplete="email" maxlength="254" required>
    <label asp-for="Password">Password (at least 8 characters)</label>
    <input asp-for="Password" type="password" minlength="8" maxlength="128" autocomplete="new-password" required>
    <label asp-for="ConfirmPassword">Confirm password</label>
    <input asp-for="ConfirmPassword" type="password" maxlength="128" autocomplete="new-password" required>
    <button type="submit">Sign Up</button>
    <p class="form-status" role="status"></p>
  </form>
  <p>Already have an account? <a asp-page="/Login">Log in</a>.</p>
</section>
```

## Pages/Signup.cshtml.cs

```csharp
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
```

## Pages/_ViewImports.cshtml

```html
@using CampusBooks
@using CampusBooks.Models
@using System.Globalization
@using Microsoft.AspNetCore.Http
@namespace CampusBooks.Pages
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

## Pages/_ViewStart.cshtml

```html
@{
    Layout = "_Layout";
}
```

## Program.cs

```csharp
using CampusBooks.Data;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<AppDb>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => {
        options.LoginPath = "/Login";
        options.Cookie.Name = "CampusBooks.Auth";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = "CampusBooks.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();
app.Services.GetRequiredService<AppDb>().Initialize();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.MapRazorPages();
app.Run();
```

## database.sql

```sql
PRAGMA journal_mode = WAL;

CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    Email TEXT NOT NULL UNIQUE COLLATE NOCASE,
    PasswordHash TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Books (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OwnerId INTEGER REFERENCES Users(Id),
    Title TEXT NOT NULL,
    Course TEXT NOT NULL,
    Condition TEXT NOT NULL CHECK (Condition IN ('Like new', 'Good', 'Fair')),
    PriceHalalas INTEGER NOT NULL CHECK (PriceHalalas BETWEEN 1 AND 1000000),
    Cover TEXT NOT NULL
);

-- The five sample listings do not belong to a registered account.
INSERT OR IGNORE INTO Books (Id, OwnerId, Title, Course, Condition, PriceHalalas, Cover) VALUES
(1, NULL, 'Web Design Basics', 'CPIS 358', 'Like new', 4500, 'web-design'),
(2, NULL, 'HTML & CSS Essentials', 'CPIS 358', 'Good', 3500, 'html-css'),
(3, NULL, 'Java Programming', 'CPCS 203', 'Good', 5500, 'java-programming'),
(4, NULL, 'Database Essentials', 'Database Systems', 'Like new', 5000, 'database'),
(5, NULL, 'Systems Analysis', 'CPIS 351', 'Fair', 3000, 'systems-analysis');
```

## wwwroot/script.js

```javascript
const bookButtons = document.querySelectorAll(".book-choice");
const searchBox = document.getElementById("book-search");
const courseFilter = document.getElementById("course-filter");
let selectedBook = null;

function showBook(button) {
  selectedBook = button;
  const row = button.closest("tr");
  const title = button.textContent.trim();
  const cover = document.getElementById("preview-cover");

  cover.src = button.dataset.cover;
  cover.alt = "Cover of " + title;
  document.getElementById("preview-title").textContent = title;
  document.getElementById("preview-description").textContent = button.dataset.summary;
  document.getElementById("preview-course").textContent = row.cells[1].textContent;
  document.getElementById("preview-condition").textContent = row.cells[2].textContent;
  document.getElementById("preview-price").textContent = row.cells[3].textContent;
  document.getElementById("book-preview").style.borderColor = button.dataset.accent;

  for (const book of bookButtons) {
    book.closest("tr").classList.toggle("selected-book", book === button);
  }
}

function filterBooks() {
  const search = searchBox.value.trim().toLowerCase();
  const course = courseFilter.value;
  let firstMatch = null;
  let count = 0;

  for (const button of bookButtons) {
    const row = button.closest("tr");
    const matchesSearch = row.textContent.toLowerCase().includes(search);
    const matchesCourse = course === "" || row.cells[1].textContent === course;
    row.hidden = !matchesSearch || !matchesCourse;

    if (!row.hidden) {
      count++;
      if (!firstMatch) firstMatch = button;
    }
  }

  document.getElementById("result-count").textContent =
    count === 0 ? "No books found." : count + (count === 1 ? " book found." : " books found.");
  document.getElementById("book-preview").hidden = count === 0;

  if (firstMatch && (!selectedBook || selectedBook.closest("tr").hidden)) {
    showBook(firstMatch);
  }
}

function addBook() {
  if (!selectedBook) return;

  const list = document.getElementById("reading-list");
  const title = selectedBook.textContent.trim();

  for (const item of list.children) {
    if (item.getAttribute("data-title") === title) return;
  }

  const item = document.createElement("li");
  item.setAttribute("data-title", title);
  item.dataset.price = parseFloat(selectedBook.closest("tr").cells[3].textContent);
  item.textContent = title + " - " + Number(item.dataset.price).toFixed(2) + " SAR";

  const remove = document.createElement("button");
  remove.type = "button";
  remove.textContent = "Remove";
  remove.setAttribute("aria-label", "Remove " + title);
  remove.addEventListener("click", function () {
    item.remove();
    updateReadingList();
  });

  item.append(remove);
  list.append(item);
  updateReadingList();
}

function updateReadingList() {
  const list = document.getElementById("reading-list");
  const count = list.children.length;
  let total = 0;

  for (const item of list.children) {
    total += Math.round(Number(item.dataset.price) * 100);
  }

  const label = count === 1 ? " book selected." : " books selected.";
  document.getElementById("reading-summary").textContent =
    count + label + " Total: " + (total / 100).toFixed(2) + " SAR.";
  document.getElementById("reading-empty").hidden = count > 0;
  document.getElementById("clear-reading-list").disabled = count === 0;
}

function clearReadingList() {
  document.getElementById("reading-list").textContent = "";
  updateReadingList();
}

function checkForm(event) {
  const form = event.target;
  const name = form.elements.namedItem("FullName");
  const email = form.elements.namedItem("Email");
  const password = form.elements.namedItem("Password");
  const confirm = form.elements.namedItem("ConfirmPassword");
  const feedback = form.querySelector(".form-status");
  let field = null;
  let message = "";

  for (const input of form.querySelectorAll("input")) {
    input.setAttribute("aria-invalid", "false");
  }

  if (name && !name.value.trim()) {
    field = name;
    message = "Enter your full name.";
  } else if (!email.value.trim() || email.validity.typeMismatch) {
    field = email;
    message = "Enter a valid email address.";
  } else if (password.value.length < 8) {
    field = password;
    message = "Use at least 8 characters for the password.";
  } else if (confirm && confirm.value !== password.value) {
    field = confirm;
    message = "The passwords do not match.";
  }

  if (field) {
    event.preventDefault();
    field.setAttribute("aria-invalid", "true");
    field.focus();
    feedback.className = "form-status error";
    feedback.textContent = message;
  }
}

if (searchBox) {
  for (const button of bookButtons) {
    button.addEventListener("click", function () { showBook(button); });
  }
  searchBox.addEventListener("input", filterBooks);
  courseFilter.addEventListener("change", filterBooks);
  document.getElementById("catalog-filters").addEventListener("submit", function (event) {
    event.preventDefault();
    filterBooks();
  });
  document.getElementById("reset-filters").addEventListener("click", function () {
    searchBox.value = "";
    courseFilter.value = "";
    filterBooks();
  });
  document.getElementById("save-book").addEventListener("click", addBook);
  document.getElementById("clear-reading-list").addEventListener("click", clearReadingList);
  filterBooks();
  updateReadingList();
}

for (const form of document.querySelectorAll(".account-form")) {
  form.addEventListener("submit", checkForm);
}
```

## wwwroot/styles.css

```css
* { box-sizing: border-box; }
[hidden] { display: none !important; }

body {
  margin: 0;
  background: #f7f6ef;
  color: #25362c;
  font: 16px/1.55 Arial, sans-serif;
}

.container { width: 92%; max-width: 1050px; margin: auto; }
main { padding: 24px 0; }
h1, h2, h3 { margin: 0 0 12px; font-family: Georgia, serif; }
p { margin: 0 0 12px; }
section[id] { scroll-margin-top: 125px; }
a { color: #245b47; }

.site-header {
  position: sticky;
  top: 0;
  z-index: 3;
  background: #fffef9;
  border-bottom: 1px solid #d4dcd2;
}

.header-content, .menu {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.header-content { justify-content: space-between; padding: 10px 0; }
.logo { display: block; width: 220px; height: 42px; }
.menu a { padding: 6px 10px; border-radius: 5px; text-decoration: none; }
.menu a:hover, .menu a[aria-current="page"] { background: #e5eee4; }

.card {
  padding: 18px;
  margin-bottom: 18px;
  border: 1px solid #d4dcd2;
  border-radius: 8px;
  background: #fffefb;
  box-shadow: 0 4px 12px #26382a12;
}

.button, button {
  display: inline-block;
  padding: 7px 12px;
  border: 1px solid #245b47;
  border-radius: 5px;
  background: #245b47;
  color: white;
  font: inherit;
  cursor: pointer;
}

a.button { text-decoration: none; }
.button:hover, button:hover { background: #194532; }
button:disabled { opacity: .65; cursor: default; }
a:focus-visible, button:focus-visible, input:focus-visible, select:focus-visible {
  outline: 2px solid #b87926;
  outline-offset: 2px;
}

/* Catalogue and book preview */
.book-layout { display: flex; flex-wrap: wrap; gap: 14px; align-items: flex-start; }
.catalogue { flex: 2 1 480px; min-width: 0; }
.preview { flex: 1 1 220px; border-width: 2px; }
.preview img { display: block; margin: 0 0 12px; border-radius: 4px; }
.filters { display: flex; flex-wrap: wrap; gap: 10px; align-items: flex-end; }
.filters label { flex: 1 1 145px; }
label { display: block; font-weight: bold; }
input, select {
  display: block;
  width: 100%;
  margin-top: 4px;
  padding: 7px;
  border: 1px solid #a9b8ad;
  border-radius: 4px;
  background: white;
  font: inherit;
}
#result-count { margin: 12px 0 6px; }
.table-scroll { overflow-x: auto; }
table { width: 100%; min-width: 420px; border-collapse: collapse; }
caption { padding: 6px 0; text-align: left; }
th, td { padding: 8px; border-bottom: 1px solid #d4dcd2; text-align: left; }
thead { background: #ebf0e9; }
td:last-child { white-space: nowrap; }
.book-choice {
  padding: 0;
  border: 0;
  background: transparent;
  color: #245b47;
  text-align: left;
  text-decoration: underline;
}
.book-choice:hover { background: transparent; color: #163a2c; }
.selected-book { background: #eaf2e9; }
#reading-list li { margin: 7px 0; }
#reading-list button { margin-left: 8px; padding: 3px 8px; font-size: .85rem; }

/* Account forms */
.account-card { max-width: 440px; margin: 12px auto; }
.account-form input { margin-bottom: 12px; }
.account-form button[type="submit"] { width: 100%; margin-bottom: 12px; }
.note { color: #526258; }
input[aria-invalid="true"] { border-color: #a4322a; background: #fff5f3; }
.form-status { padding: 8px; border-radius: 4px; }
.form-status:empty { display: none; }
.error { color: #8c2b23; background: #fff0ee; }
.success { color: #235438; background: #e8f2e7; }

footer { padding: 12px; text-align: center; border-top: 1px solid #d4dcd2; }
footer p { margin: 0; }

@media (max-width: 550px) {
  .header-content { align-items: flex-start; flex-direction: column; }
  .menu a { padding: 5px 7px; }
  .card { padding: 12px; }
}

/* Book management */
.manage-tools { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; margin: 18px 0; }
.manage-tools input, .manage-tools select { width: auto; flex: 1 1 180px; }
.book-form { max-width: 620px; margin: auto; }
.book-form input, .book-form select { margin-bottom: 12px; }
.actions { display: flex; align-items: center; gap: 12px; }
.actions form, .menu form { margin: 0; }
.actions button, .menu button { padding: 5px 9px; font-size: 14px; }
.danger { background: #8c2b23; border-color: #8c2b23; }
.check-label { display: flex; align-items: center; gap: 8px; margin: 8px 0 14px; font-weight: normal; }
.check-label input { width: auto; margin: 0; }
.validation-summary-valid { display: none; }
.validation-summary-errors { padding: 10px; margin-bottom: 12px; border-radius: 4px; }
.validation-summary-errors ul { margin: 0; padding-left: 20px; }
```
