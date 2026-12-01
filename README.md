# Campus Books Assignment 3

ASP.NET Core Razor Pages with SQLite. The project keeps the Campus Books layout and JavaScript interactions from Assignment 2.

The project uses Microsoft.Data.Sqlite 10.0.15. App_Data/campus-books.db contains five sample books. No account or password is pre-created.

Signup and Login process real POST forms. My Books searches the database and lets a signed-in user add, edit and delete their own books. The updated version adds price ordering. Passwords are hashed, SQL uses parameters and Razor Pages adds anti-forgery tokens to POST forms.

CampusBooks.Email is an optional 30-day remembered-email cookie. CampusBooks.Auth is the framework authentication cookie. Session state stores the Home catalogue visit count with a 30-minute idle timeout. The reading list remains temporary page data.

The source is intended for an Assignment_3 folder in the existing Campus-Books repository. Upload clean source from the ZIP; exclude bin, obj and App_Data generated during local runs. GitHub Pages hosts static pages and cannot run this ASP.NET application.

See README_AR.txt for the database and repository notes, and NAJEEB_CHANGES.txt for the proposed collaboration update.
