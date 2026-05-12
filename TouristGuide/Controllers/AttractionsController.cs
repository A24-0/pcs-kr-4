using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TouristGuide.Data;
using TouristGuide.Models;
using TouristGuide.Services;

namespace TouristGuide.Controllers;

public class AttractionsController(GuideDbContext db, IWebHostEnvironment env) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct = default)
    {
        var a = await db.Attractions.AsNoTracking()
            .Include(x => x.City)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return a == null ? NotFound() : View(a);
    }

    [HttpGet]
    public async Task<IActionResult> ForCity(int cityId, CancellationToken ct = default)
    {
        var list = await db.Attractions.AsNoTracking()
            .Where(a => a.CityId == cityId)
            .OrderBy(a => a.Name)
            .ToListAsync(ct);
        var city = await db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cityId, ct);
        if (city == null) return NotFound();
        ViewBag.CityName = city.Name;
        ViewBag.CityId = cityId;
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int cityId, CancellationToken ct = default)
    {
        if (!await db.Cities.AnyAsync(c => c.Id == cityId, ct)) return NotFound();
        return View(new Attraction { CityId = cityId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 12_582_912)]
    public async Task<IActionResult> Create(Attraction model, IFormFile? photo, CancellationToken ct = default)
    {
        if (!await db.Cities.AnyAsync(c => c.Id == model.CityId, ct))
            ModelState.AddModelError(nameof(model.CityId), "Город не найден");
        ModelState.Remove(nameof(model.PhotoUrl));
        model.Name = model.Name.Trim();
        if (!ModelState.IsValid) return View(model);

        if (await db.Attractions.AnyAsync(a => a.CityId == model.CityId && a.Name == model.Name, ct))
        {
            ModelState.AddModelError(nameof(model.Name), "В этом городе уже есть достопримечательность с таким названием.");
            return View(model);
        }

        if (photo is { Length: > 0 })
            model.PhotoUrl = await UploadedImageStorage.SaveAsync(env, photo, "attractions", ct);

        db.Attractions.Add(model);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Не удалось сохранить: возможно, запись уже существует.");
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct = default)
    {
        var a = await db.Attractions.FindAsync([id], ct);
        return a == null ? NotFound() : View(a);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 12_582_912)]
    public async Task<IActionResult> Edit(int id, Attraction model, IFormFile? photo, CancellationToken ct = default)
    {
        if (id != model.Id) return BadRequest();
        ModelState.Remove(nameof(model.PhotoUrl));
        model.Name = model.Name.Trim();
        if (!ModelState.IsValid) return View(model);

        var a = await db.Attractions.FindAsync([id], ct);
        if (a == null) return NotFound();

        if (await db.Attractions.AnyAsync(x => x.Id != id && x.CityId == model.CityId && x.Name == model.Name, ct))
        {
            ModelState.AddModelError(nameof(model.Name), "В этом городе уже есть достопримечательность с таким названием.");
            return View(model);
        }

        a.Name = model.Name;
        a.ShortDescription = model.ShortDescription;
        a.History = model.History;
        a.OpeningHours = model.OpeningHours;
        a.VisitCost = model.VisitCost;

        if (photo is { Length: > 0 })
        {
            var path = await UploadedImageStorage.SaveAsync(env, photo, "attractions", ct);
            if (path != null) a.PhotoUrl = path;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Не удалось сохранить: конфликт с уже существующей записью.");
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var a = await db.Attractions.AsNoTracking().Include(x => x.City).FirstOrDefaultAsync(x => x.Id == id, ct);
        return a == null ? NotFound() : View(a);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct = default)
    {
        var a = await db.Attractions.FindAsync([id], ct);
        if (a == null) return NotFound();
        var cityId = a.CityId;
        db.Attractions.Remove(a);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(ForCity), new { cityId });
    }

    [HttpGet]
    public async Task<IActionResult> PaidOnly(CancellationToken ct = default)
    {
        var list = await db.Attractions.AsNoTracking()
            .Include(a => a.City)
            .Where(a => a.VisitCost != null && a.VisitCost > 0)
            .OrderBy(a => a.Name)
            .ToListAsync(ct);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Random(CancellationToken ct = default)
    {
        var count = await db.Attractions.CountAsync(ct);
        if (count == 0) return RedirectToAction("Index", "Cities");
        var rnd = new Random();
        var skip = rnd.Next(0, count);
        var id = await db.Attractions.OrderBy(a => a.Id).Skip(skip).Select(a => a.Id).FirstAsync(ct);
        return RedirectToAction(nameof(Details), new { id });
    }
}
