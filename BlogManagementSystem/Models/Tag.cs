using System.ComponentModel.DataAnnotations;

namespace BlogManagementSystem.Models;

public class Tag
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Name { get; set; } = null!;

    [Required, MaxLength(60)]
    public string Slug { get; set; } = null!;

    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}