namespace BlogManagementSystem.ViewModels
{
    public class AdminUserVm
    {
        public string Id { get; set; } = null!;
        public string UserName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public bool IsEmailConfirmed { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsAuthor { get; set; }
        public bool IsLockedOut { get; set; }
    }
}