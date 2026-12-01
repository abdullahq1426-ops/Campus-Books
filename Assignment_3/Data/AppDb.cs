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

    public List<Book> GetBooks(int ownerId = 0, string? search = null, string? sort = null)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT Id, OwnerId, Title, Course, Condition, PriceHalalas, Cover
            FROM Books WHERE ($owner = 0 OR OwnerId = $owner)
            AND (Title LIKE $search OR Course LIKE $search)";
        if (sort == "price-low") command.CommandText += " ORDER BY PriceHalalas, Id";
        else if (sort == "price-high") command.CommandText += " ORDER BY PriceHalalas DESC, Id";
        else command.CommandText += " ORDER BY Id";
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
