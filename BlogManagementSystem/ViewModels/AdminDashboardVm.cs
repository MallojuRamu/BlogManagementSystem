namespace BlogManagementSystem.ViewModels;

public class AdminDashboardVm
{
    public int TotalUsers { get; set; }
    public int TotalPosts { get; set; }
    public int PublishedPosts { get; set; }
    public int DraftPosts { get; set; }
    public int PendingComments { get; set; }
    public int TotalCategories { get; set; }
    public int TotalTags { get; set; }
}