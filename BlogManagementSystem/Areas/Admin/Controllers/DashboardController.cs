using BlogManagementSystem.Data;
using BlogManagementSystem.Models;
using BlogManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogManagementSystem.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardVm
        {
            TotalUsers = await _userManager.Users.CountAsync(),
            TotalPosts = await _db.Posts.CountAsync(),
            PublishedPosts = await _db.Posts.CountAsync(p => p.Published),
            DraftPosts = await _db.Posts.CountAsync(p => !p.Published),
            PendingComments = await _db.Comments.CountAsync(c => c.Status == CommentStatus.Pending),
            TotalCategories = await _db.Categories.CountAsync(),
            TotalTags = await _db.Tags.CountAsync()
        };

        return View(vm);
    }
}