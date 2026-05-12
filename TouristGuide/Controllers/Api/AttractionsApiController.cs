using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TouristGuide.Data;

namespace TouristGuide.Controllers.Api;

[Route("api/attractions")]
[ApiController]
public class AttractionsApiController(GuideDbContext db) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var a = await db.Attractions.AsNoTracking()
            .Include(x => x.City)
            .Where(x => x.Id == id)
            .Select(x => new AttractionDetailDto(
                x.Id, x.Name, x.History, x.PhotoUrl, x.OpeningHours, x.VisitCost,
                x.CityId, x.City.Name))
            .FirstOrDefaultAsync(ct);
        return a == null ? NotFound() : Ok(a);
    }

    [HttpGet("by-city/{cityId:int}")]
    public async Task<IActionResult> ByCity(int cityId, CancellationToken ct)
    {
        var list = await db.Attractions.AsNoTracking()
            .Where(a => a.CityId == cityId)
            .OrderBy(a => a.Name)
            .Select(a => new AttractionDetailDto(a.Id, a.Name, a.History, a.PhotoUrl, a.OpeningHours, a.VisitCost, a.CityId, a.City.Name))
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q)) return BadRequest();
        var t = q.Trim();
        var list = await db.Attractions.AsNoTracking()
            .Where(a => a.Name.Contains(t))
            .OrderBy(a => a.Name)
            .Take(50)
            .Select(a => new { a.Id, a.Name, a.CityId })
            .ToListAsync(ct);
        return Ok(list);
    }
}

public record AttractionDetailDto(int Id, string Name, string? History, string? PhotoUrl, string? OpeningHours, decimal? VisitCost, int CityId, string? CityName);
