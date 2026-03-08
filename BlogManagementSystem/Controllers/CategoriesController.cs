using BlogManagementSystem.Data;
using BlogManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace BlogManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _db;
    public CategoriesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Categories.OrderBy(c => c.Name).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View(new Category());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        ModelState.Remove(nameof(Category.Slug));
        if (!ModelState.IsValid) return View(category);

        category.Slug = await GenerateUniqueSlugAsync(category.Name);
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category updated)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        ModelState.Remove(nameof(Category.Slug));
        if (!ModelState.IsValid) return View(updated);

        var oldName = category.Name;
        category.Name = updated.Name;
        category.Description = updated.Description;

        if (!string.Equals(oldName, updated.Name, StringComparison.OrdinalIgnoreCase))
            category.Slug = await GenerateUniqueSlugAsync(updated.Name, category.Id);

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, int? currentId = null)
    {
        string slug = Slugify(name);
        string baseSlug = slug;
        int count = 2;

        while (await _db.Categories.AnyAsync(c => c.Slug == slug && (currentId == null || c.Id != currentId)))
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