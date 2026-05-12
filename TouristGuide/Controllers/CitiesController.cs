using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TouristGuide.Data;
using TouristGuide.Models;
using TouristGuide.Services;

namespace TouristGuide.Controllers;

public class CitiesController(GuideDbContext db, IWebHostEnvironment env) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? region, int page = 1, int pageSize = 12, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 4, 48);

        var query = db.Cities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(c => c.Name.Contains(term) || c.Region.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(region))
            query = query.Where(c => c.Region == region);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        ViewBag.Query = q;
        ViewBag.Region = region;
        ViewBag.Page = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Regions = await db.Cities.AsNoTracking().Select(c => c.Region).Distinct().OrderBy(r => r).ToListAsync(ct);

        return View(items);
    }

    [HttpGet]
    public IActionResult Search(string? term) => RedirectToAction(nameof(Index), new { q = term });

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct = default)
    {
        var city = await db.Cities.AsNoTracking()
            .Include(c => c.Attractions.OrderBy(a => a.Name))
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        return city == null ? NotFound() : View(city);
    }

    [HttpGet]
    public async Task<IActionResult> ByRegion(string region, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(region)) return RedirectToAction(nameof(Index));
        return RedirectToAction(nameof(Index), new { region = region.Trim() });
    }

    [HttpGet]
    public async Task<IActionResult> Stats(CancellationToken ct = default)
    {
        var vm = new CityStatsVm(
            await db.Cities.CountAsync(ct),
            await db.Attractions.CountAsync(ct),
            await db.Cities.AverageAsync(c => (double)c.Population, ct));
        return View(vm);
    }

    [HttpGet]
    public IActionResult Create() => View(new City());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 12_582_912)]
    public async Task<IActionResult> Create(
        City model,
        IFormFile? cityPhoto,
        IFormFile? coatOfArmsPhoto,
        CancellationToken ct = default)
    {
        ModelState.Remove(nameof(model.PhotoUrl));
        ModelState.Remove(nameof(model.CoatOfArmsUrl));
        model.Name = model.Name.Trim();
        model.Region = model.Region.Trim();
        if (!ModelState.IsValid) return View(model);

        if (await db.Cities.AnyAsync(c => c.Name == model.Name && c.Region == model.Region, ct))
        {
            ModelState.AddModelError(nameof(model.Name), "Город с таким названием и регионом уже существует.");
            return View(model);
        }

        if (cityPhoto is { Length: > 0 })
            model.PhotoUrl = await UploadedImageStorage.SaveAsync(env, cityPhoto, "cities", ct);
        if (coatOfArmsPhoto is { Length: > 0 })
            model.CoatOfArmsUrl = await UploadedImageStorage.SaveAsync(env, coatOfArmsPhoto, "heraldry", ct);

        db.Cities.Add(model);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Не удалось сохранить: возможно, такой город уже есть.");
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
    {
        var city = await db.Cities.FindAsync([id], ct);
        return city == null ? NotFound() : View(city);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 12_582_912)]
    public async Task<IActionResult> Edit(
        int id,
        City model,
        IFormFile? cityPhoto,
        IFormFile? coatOfArmsPhoto,
        CancellationToken ct = default)
    {
        if (id != model.Id) return BadRequest();

        var city = await db.Cities.FindAsync([id], ct);
        if (city == null) return NotFound();

        ModelState.Remove(nameof(model.PhotoUrl));
        ModelState.Remove(nameof(model.CoatOfArmsUrl));
        model.Name = model.Name.Trim();
        model.Region = model.Region.Trim();
        if (!ModelState.IsValid) return View(model);

        if (await db.Cities.AnyAsync(c => c.Id != id && c.Name == model.Name && c.Region == model.Region, ct))
        {
            ModelState.AddModelError(nameof(model.Name), "Город с таким названием и регионом уже существует.");
            return View(model);
        }

        city.Name = model.Name;
        city.Region = model.Region;
        city.Population = model.Population;
        city.History = model.History;

        if (cityPhoto is { Length: > 0 })
        {
            var path = await UploadedImageStorage.SaveAsync(env, cityPhoto, "cities", ct);
            if (path != null) city.PhotoUrl = path;
        }

        if (coatOfArmsPhoto is { Length: > 0 })
        {
            var path = await UploadedImageStorage.SaveAsync(env, coatOfArmsPhoto, "heraldry", ct);
            if (path != null) city.CoatOfArmsUrl = path;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Не удалось сохранить: конфликт с уже существующим городом.");
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var city = await db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return city == null ? NotFound() : View(city);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct = default)
    {
        var city = await db.Cities.FindAsync([id], ct);
        if (city == null) return NotFound();
        db.Cities.Remove(city);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ExportJson(CancellationToken ct = default)
    {
        var data = await db.Cities.AsNoTracking().Select(c => new { c.Id, c.Name, c.Region, c.Population }).ToListAsync(ct);
        return Json(data);
    }
}

public record CityStatsVm(int Cities, int Attractions, double AvgPopulation);
