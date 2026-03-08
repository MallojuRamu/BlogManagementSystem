using System.ComponentModel.DataAnnotations;

namespace BlogManagementSystem.Models;

public class Post
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = null!;

    [Required, MaxLength(220)]
    public string Slug { get; set; } = null!;

    [Required]
    public string Content { get; set; } = null!;

    [MaxLength(500)]
    public string? Excerpt { get; set; }

    public bool Published { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public bool IsDeleted { get; set; } = false;

    // ✅ Author (Identity user)
    [Required]
    public string AuthorId { get; set; } = null!;

    public ApplicationUser Author { get; set; } = null!;

    // ✅ Category (optional for now; we’ll use it soon)
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    // ✅ Tags
    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}