using System.ComponentModel.DataAnnotations;

namespace BlogManagementSystem.Models;

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = null!;

    [Required, MaxLength(90)]
    public string Slug { get; set; } = null!;

    [MaxLength(200)]
    public string? Description { get; set; }
}