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
