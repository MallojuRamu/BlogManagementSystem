using BlogManagementSystem.Data;
using BlogManagementSystem.Models;
using BlogManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace BlogManagementSystem.Controllers;

public class PostsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public PostsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // ✅ Public list: Published only + Search/Filter/Pagination
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, int? tagId, int page = 1)
    {
        const int pageSize = 5;
        if (page < 1) page = 1;

        var query = _db.Posts
            .AsNoTracking()
            .Where(p => p.Published && !p.IsDeleted)
            .Include(p => p.Author)
            .Include(p => p.Category)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Comments)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Title.Contains(search) ||
                p.Content.Contains(search));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (tagId.HasValue)
        {
            query = query.Where(p => p.PostTags.Any(pt => pt.TagId == tagId.Value));
        }

        var totalPosts = await query.CountAsync();

        var posts = await query
            .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.TotalPages = (int)Math.Ceiling(totalPosts / (double)pageSize);
        ViewBag.CurrentPage = page;

        ViewBag.Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        ViewBag.Tags = await _db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync();

        ViewBag.Search = search;
        ViewBag.SelectedCategory = categoryId;
        ViewBag.SelectedTag = tagId;

        return View(posts);
    }

    // ✅ Public details by slug (includes tags + comments)
    [HttpGet]
    public async Task<IActionResult> Details(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return NotFound();

        var post = await _db.Posts
            .AsNoTracking()
            .Where(p => p.Published && p.Slug == slug && !p.IsDeleted)
            .Include(p => p.Author)
            .Include(p => p.Category)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .Include(p => p.Comments)
            .FirstOrDefaultAsync();

        if (post == null) return NotFound();
        return View(post);
    }

    // ✅ Manage: Admin sees all, Author sees own (exclude deleted)
    [Authorize(Roles = "Admin,Author")]
    [HttpGet]
    public async Task<IActionResult> Manage()
    {
        var userId = _userManager.GetUserId(User);

        var query = _db.Posts.AsQueryable();

        query = query.Where(p => !p.IsDeleted);

        if (!User.IsInRole("Admin"))
            query = query.Where(p => p.AuthorId == userId);

        var posts = await query
            .Include(p => p.Category)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(posts);
    }

    // ✅ Create (GET) - ViewModel
    [Authorize(Roles = "Admin,Author")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new PostEditVm
        {
            Post = new Post(),
            AllCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync(),
            AllTags = await _db.Tags.OrderBy(t => t.Name).ToListAsync()
        };

        return View(vm);
    }

    // ✅ Create (POST) - ViewModel + save tags
    [Authorize(Roles = "Admin,Author")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PostEditVm vm, bool publish)
    {
        ModelState.Remove("Post.AuthorId");
        ModelState.Remove("Post.Author");
        ModelState.Remove("Post.Slug");
        ModelState.Remove("Post.CreatedAt");
        ModelState.Remove("Post.UpdatedAt");
        ModelState.Remove("Post.PublishedAt");
        ModelState.Remove("Post.Category");
        ModelState.Remove("Post.PostTags");

        if (!ModelState.IsValid)
        {
            vm.AllCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            vm.AllTags = await _db.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(vm);
        }

        var post = vm.Post;
        post.AuthorId = _userManager.GetUserId(User)!;
        post.Slug = await GenerateUniqueSlugAsync(post.Title);
        post.CreatedAt = DateTime.UtcNow;

        if (publish)
        {
            post.Published = true;
            post.PublishedAt = DateTime.UtcNow;
        }

        _db.Posts.Add(post);
        await _db.SaveChangesAsync();

        if (vm.SelectedTagIds?.Any() == true)
        {
            var postTags = vm.SelectedTagIds.Distinct()
                .Select(tagId => new PostTag { PostId = post.Id, TagId = tagId })
                .ToList();

            _db.PostTags.AddRange(postTags);
            await _db.SaveChangesAsync();
        }

        // ✅ TOAST
        TempData["ToastMessage"] = "Post created successfully!";
        TempData["ToastType"] = "success";

        return RedirectToAction(nameof(Manage));
    }

    // ✅ Edit (GET) - ViewModel + preselect tags
    [Authorize(Roles = "Admin,Author")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var post = await _db.Posts
            .Include(p => p.PostTags)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null) return NotFound();

        if (!User.IsInRole("Admin") && post.AuthorId != _userManager.GetUserId(User))
            return Forbid();

        var vm = new PostEditVm
        {
            Post = post,
            SelectedTagIds = post.PostTags.Select(pt => pt.TagId).ToList(),
            AllCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync(),
            AllTags = await _db.Tags.OrderBy(t => t.Name).ToListAsync()
        };

        return View(vm);
    }

    // ✅ Edit (POST) - update post + update tags
    [Authorize(Roles = "Admin,Author")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PostEditVm vm, bool publish)
    {
        var post = await _db.Posts
            .Include(p => p.PostTags)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null) return NotFound();

        if (!User.IsInRole("Admin") && post.AuthorId != _userManager.GetUserId(User))
            return Forbid();

        ModelState.Remove("Post.AuthorId");
        ModelState.Remove("Post.Author");
        ModelState.Remove("Post.Slug");
        ModelState.Remove("Post.CreatedAt");
        ModelState.Remove("Post.UpdatedAt");
        ModelState.Remove("Post.PublishedAt");
        ModelState.Remove("Post.Category");
        ModelState.Remove("Post.PostTags");

        if (!ModelState.IsValid)
        {
            vm.AllCategories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            vm.AllTags = await _db.Tags.OrderBy(t => t.Name).ToListAsync();
            return View(vm);
        }

        var oldTitle = post.Title;

        post.Title = vm.Post.Title;
        post.Excerpt = vm.Post.Excerpt;
        post.Content = vm.Post.Content;
        post.CategoryId = vm.Post.CategoryId;
        post.UpdatedAt = DateTime.UtcNow;

        if (!string.Equals(oldTitle, vm.Post.Title, StringComparison.OrdinalIgnoreCase))
            post.Slug = await GenerateUniqueSlugAsync(vm.Post.Title, post.Id);

        if (publish && !post.Published)
        {
            post.Published = true;
            post.PublishedAt = DateTime.UtcNow;
        }

        _db.PostTags.RemoveRange(post.PostTags);

        if (vm.SelectedTagIds?.Any() == true)
        {
            var newPostTags = vm.SelectedTagIds.Distinct()
                .Select(tagId => new PostTag { PostId = post.Id, TagId = tagId })
                .ToList();

            _db.PostTags.AddRange(newPostTags);
        }

        await _db.SaveChangesAsync();

        // ✅ TOAST
        TempData["ToastMessage"] = "Post updated successfully!";
        TempData["ToastType"] = "success";

        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Trash()
    {
        var posts = await _db.Posts
            .Where(p => p.IsDeleted)
            .Include(p => p.Author)
            .Include(p => p.Category)
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
            .ToListAsync();

        return View(posts);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Restore(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();

        post.IsDeleted = false;
        post.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // ✅ TOAST
        TempData["ToastMessage"] = "Post restored from trash!";
        TempData["ToastType"] = "success";

        return RedirectToAction(nameof(Trash));
    }

    // ✅ Delete (Soft delete)
    [Authorize(Roles = "Admin,Author")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();

        if (!User.IsInRole("Admin") && post.AuthorId != _userManager.GetUserId(User))
            return Forbid();

        post.IsDeleted = true;
        post.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // ✅ TOAST
        TempData["ToastMessage"] = "Post moved to trash.";
        TempData["ToastType"] = "warning";

        return RedirectToAction(nameof(Manage));
    }

    // ----------------------------
    // Slug helpers
    // ----------------------------
    private async Task<string> GenerateUniqueSlugAsync(string title, int? currentPostId = null)
    {
        string slug = Slugify(title);
        string baseSlug = slug;
        int count = 2;

        while (await _db.Posts.AnyAsync(p => p.Slug == slug && (currentPostId == null || p.Id != currentPostId)))
            slug = $"{baseSlug}-{count++}";

        return slug;
    }

    private static string Slugify(string title)
    {
        var slug = title.ToLowerInvariant().Trim();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        return slug.Trim('-');
    }
}