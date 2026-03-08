using BlogManagementSystem.Models;
using BlogManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogManagementSystem.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]/{id?}")]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // GET: /Admin/Users/Index?search=
    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var usersQuery = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            usersQuery = usersQuery.Where(u =>
                (u.UserName != null && u.UserName.Contains(search)) ||
                (u.Email != null && u.Email.Contains(search)));

            ViewBag.Search = search;
        }

        var users = await usersQuery.OrderBy(u => u.UserName).ToListAsync();

        var list = new List<AdminUserVm>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var isLocked = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow;

            list.Add(new AdminUserVm
            {
                Id = u.Id,
                UserName = u.UserName ?? u.Email ?? "<no-name>",
                Email = u.Email ?? "",
                IsEmailConfirmed = u.EmailConfirmed,
                IsAdmin = roles.Contains("Admin"),
                IsAuthor = roles.Contains("Author"),
                IsLockedOut = isLocked
            });
        }

        return View(list);
    }

    // GET: /Admin/Users/EditRoles/{id}
    [HttpGet]
    public async Task<IActionResult> EditRoles(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);

        var vm = new EditUserRolesVm
        {
            UserId = user.Id,
            UserName = user.UserName ?? user.Email ?? "",
            IsAdmin = roles.Contains("Admin"),
            IsAuthor = roles.Contains("Author"),
            LockoutEnabled = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow
        };

        return View(vm);
    }

    // POST: /Admin/Users/EditRoles/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRoles(string id, EditUserRolesVm vm)
    {
        if (string.IsNullOrWhiteSpace(id) || id != vm.UserId)
            return BadRequest("Route id and form UserId mismatch.");

        var user = await _userManager.FindByIdAsync(vm.UserId);
        if (user == null) return NotFound();

        // Ensure lockout is enabled for this user (IMPORTANT)
        await _userManager.SetLockoutEnabledAsync(user, true);

        var roles = await _userManager.GetRolesAsync(user);

        // Admin role
        IdentityResult r1 = IdentityResult.Success;
        if (vm.IsAdmin && !roles.Contains("Admin"))
            r1 = await _userManager.AddToRoleAsync(user, "Admin");
        else if (!vm.IsAdmin && roles.Contains("Admin"))
            r1 = await _userManager.RemoveFromRoleAsync(user, "Admin");

        // Author role
        IdentityResult r2 = IdentityResult.Success;
        if (vm.IsAuthor && !roles.Contains("Author"))
            r2 = await _userManager.AddToRoleAsync(user, "Author");
        else if (!vm.IsAuthor && roles.Contains("Author"))
            r2 = await _userManager.RemoveFromRoleAsync(user, "Author");

        // If role operations failed, show why
        if (!r1.Succeeded || !r2.Succeeded)
        {
            var errors = r1.Errors.Concat(r2.Errors).Select(e => e.Description);
            TempData["ToastMessage"] = "Failed: " + string.Join(" | ", errors);
            TempData["ToastType"] = "danger";
            return RedirectToAction(nameof(EditRoles), new { id = vm.UserId });
        }

        // Lock / unlock
        if (vm.LockoutEnabled)
        {
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        }
        else
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
        }

        TempData["ToastMessage"] = "User updated successfully.";
        TempData["ToastType"] = "success";

        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Users/ToggleLock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        // Ensure lockout is enabled (IMPORTANT)
        await _userManager.SetLockoutEnabledAsync(user, true);

        var isLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;

        if (isLocked)
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            TempData["ToastMessage"] = "User unlocked.";
            TempData["ToastType"] = "info";
        }
        else
        {
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            TempData["ToastMessage"] = "User locked.";
            TempData["ToastType"] = "warning";
        }

        return RedirectToAction(nameof(Index));
    }
}