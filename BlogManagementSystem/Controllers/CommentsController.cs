using BlogManagementSystem.Data;
using BlogManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogManagementSystem.Controllers;

public class CommentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CommentsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Public: submit a comment
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PostId,AuthorName,Email,Content")] Comment comment)
    {
        if (comment.PostId <= 0)
        {
            TempData["ToastMessage"] = "Invalid post. Please try again.";
            TempData["ToastType"] = "danger";
            return RedirectToAction("Index", "Posts");
        }

        if (!ModelState.IsValid)
        {
            var errors = string.Join(" | ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

            // keep your old UI message (optional)
            TempData["CommentError"] = errors;

            // ✅ toast
            TempData["ToastMessage"] = "Comment failed: " + errors;
            TempData["ToastType"] = "danger";

            var pFail = await _db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == comment.PostId);
            if (pFail != null) return RedirectToAction("Details", "Posts", new { slug = pFail.Slug });

            return RedirectToAction("Index", "Posts");
        }

        comment.CreatedAt = DateTime.UtcNow;
        comment.Status = CommentStatus.Pending;
        comment.ModeratedAt = null;
        comment.ModeratedByUserId = null;
        comment.ModerationReason = null;

        _db.Comments.Add(comment);
        await _db.SaveChangesAsync();

        // keep your old UI message (optional)
        TempData["CommentSuccess"] = "Comment submitted! It will appear after admin approval.";

        // ✅ toast
        TempData["ToastMessage"] = "Comment submitted! Waiting for admin approval.";
        TempData["ToastType"] = "info";

        var post = await _db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == comment.PostId);
        if (post != null) return RedirectToAction("Details", "Posts", new { slug = post.Slug });

        return RedirectToAction("Index", "Posts");
    }

    // Admin: view all comments (Moderation)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Moderate()
    {
        var comments = await _db.Comments
            .Include(c => c.Post)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(comments);
    }

    // Admin: approve
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(int id)
    {
        var comment = await _db.Comments.FindAsync(id);
        if (comment == null) return NotFound();

        comment.Status = CommentStatus.Approved;
        comment.ModeratedAt = DateTime.UtcNow;
        comment.ModeratedByUserId = _userManager.GetUserId(User);
        await _db.SaveChangesAsync();

        TempData["ToastMessage"] = "Comment approved!";
        TempData["ToastType"] = "success";

        return RedirectToAction(nameof(Moderate));
    }

    // Admin: reject
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var comment = await _db.Comments.FindAsync(id);
        if (comment == null) return NotFound();

        comment.Status = CommentStatus.Rejected;
        comment.ModeratedAt = DateTime.UtcNow;
        comment.ModeratedByUserId = _userManager.GetUserId(User);
        comment.ModerationReason = reason;
        await _db.SaveChangesAsync();

        TempData["ToastMessage"] = "Comment rejected.";
        TempData["ToastType"] = "danger";

        return RedirectToAction(nameof(Moderate));
    }

    // Admin: delete comment
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var comment = await _db.Comments.FindAsync(id);
        if (comment == null) return NotFound();

        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync();

        TempData["ToastMessage"] = "Comment deleted.";
        TempData["ToastType"] = "warning";

        return RedirectToAction(nameof(Moderate));
    }
}