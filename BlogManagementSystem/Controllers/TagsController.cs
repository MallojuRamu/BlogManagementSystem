using BlogManagementSystem.Data;
using BlogManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace BlogManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class TagsController : Controller
{
    private readonly ApplicationDbContext _db;
    public TagsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Tags.OrderBy(t => t.Name).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View(new Tag());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Tag tag)
    {
        ModelState.Remove(nameof(Tag.Slug));
        ModelState.Remove(nameof(Tag.PostTags));

        if (!ModelState.IsValid) return View(tag);

        tag.Slug = await GenerateUniqueSlugAsync(tag.Name);
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var tag = await _db.Tags.FindAsync(id);
        return tag == null ? NotFound() : View(tag);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Tag updated)
    {
        var tag = await _db.Tags.FindAsync(id);
        if (tag == null) return NotFound();

        ModelState.Remove(nameof(Tag.Slug));
        ModelState.Remove(nameof(Tag.PostTags));

        if (!ModelState.IsValid) return View(updated);

        var oldName = tag.Name;
        tag.Name = updated.Name;

        if (!string.Equals(oldName, updated.Name, StringComparison.OrdinalIgnoreCase))
            tag.Slug = await GenerateUniqueSlugAsync(updated.Name, tag.Id);

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var tag = await _db.Tags.FindAsync(id);
        if (tag == null) return NotFound();

        _db.Tags.Remove(tag);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, int? currentId = null)
    {
        string slug = Slugify(name);
        string baseSlug = slug;
        int count = 2;

        while (await _db.Tags.AnyAsync(t => t.Slug == slug && (currentId == null || t.Id != currentId)))
            slug = $"{baseSlug}-{count++}";

        return slug;
    }

    private static string Slugify(string input)
    {
        var slug = input.ToLowerInvariant().Trim();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-");
        return slug.Trim('-');
    }
}