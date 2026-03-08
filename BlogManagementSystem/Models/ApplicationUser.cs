using Microsoft.AspNetCore.Identity;

namespace BlogManagementSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? DisplayName { get; set; }
    }
}
