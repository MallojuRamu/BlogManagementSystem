namespace BlogManagementSystem.ViewModels
{
    public class EditUserRolesVm
    {
        public string UserId { get; set; } = null!;
        public string UserName { get; set; } = null!;
        public bool IsAdmin { get; set; }
        public bool IsAuthor { get; set; }
        public bool LockoutEnabled { get; set; }
    }
}