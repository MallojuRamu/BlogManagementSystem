using BlogManagementSystem.Models;

namespace BlogManagementSystem.ViewModels;

public class PostEditVm
{
    public Post Post { get; set; } = new Post();

    // Selected Tag IDs from checkboxes
    public List<int> SelectedTagIds { get; set; } = new();

    // All tags for display
    public List<Tag> AllTags { get; set; } = new();

    // All categories for dropdown
    public List<Category> AllCategories { get; set; } = new();
}