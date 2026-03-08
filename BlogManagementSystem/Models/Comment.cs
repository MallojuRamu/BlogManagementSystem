using System.ComponentModel.DataAnnotations;

namespace BlogManagementSystem.Models;

public enum CommentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public class Comment
{
    public int Id { get; set; }

    public int PostId { get; set; }
    public Post? Post { get; set; }

    [Required, MaxLength(80)]
    public string AuthorName { get; set; } = null!;

    [MaxLength(120)]
    public string? Email { get; set; }

    [Required, MaxLength(1000)]
    public string Content { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CommentStatus Status { get; set; } = CommentStatus.Pending;

    public DateTime? ModeratedAt { get; set; }
    public string? ModeratedByUserId { get; set; }
    public string? ModerationReason { get; set; }
}