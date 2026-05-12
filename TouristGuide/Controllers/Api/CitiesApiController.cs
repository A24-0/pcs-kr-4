using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TouristGuide.Data;

namespace TouristGuide.Controllers.Api;

[Route("api/cities")]
[ApiController]
public class CitiesApiController(GuideDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? q, CancellationToken ct)
    {
        var query = db.Cities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim();
            query = query.Where(c => c.Name.Contains(t));
        }

        var list = await query.OrderBy(c => c.Name)
            .Select(c => new CityDto(c.Id, c.Name, c.Region, c.Population, c.PhotoUrl))
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var c = await db.Cities.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CityDetailDto(x.Id, x.Name, x.Region, x.Population, x.History, x.CoatOfArmsUrl, x.PhotoUrl,
                x.Attractions.OrderBy(a => a.Name).Select(a => new AttractionBriefDto(a.Id, a.Name, a.ShortDescription, a.PhotoUrl))))
            .FirstOrDefaultAsync(ct);
        return c == null ? NotFound() : Ok(c);
    }

    [HttpGet("{id:int}/attractions")]
    public async Task<IActionResult> GetAttractions(int id, CancellationToken ct)
    {
        if (!await db.Cities.AnyAsync(c => c.Id == id, ct)) return NotFound();
        var list = await db.Attractions.AsNoTracking()
            .Where(a => a.CityId == id)
            .OrderBy(a => a.Name)
            .Select(a => new AttractionBriefDto(a.Id, a.Name, a.ShortDescription, a.PhotoUrl))
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("count")]
    public async Task<IActionResult> Count([FromQuery] string? region, CancellationToken ct)
    {
        var q = db.Cities.AsNoTracking();
        var n = string.IsNullOrWhiteSpace(region)
            ? await q.CountAsync(ct)
            : await q.CountAsync(c => c.Region == region, ct);
        return Ok(new { count = n });
    }

    [HttpGet("regions")]
    public async Task<IActionResult> Regions(CancellationToken ct)
    {
        var r = await db.Cities.AsNoTracking().Select(c => c.Region).Distinct().OrderBy(x => x).ToListAsync(ct);
        return Ok(r);
    }
}

public record CityDto(int Id, string Name, string Region, int Population, string? PhotoUrl);
public record CityDetailDto(int Id, string Name, string Region, int Population, string? History, string? CoatOfArmsUrl, string? PhotoUrl, IEnumerable<AttractionBriefDto> Attractions);
public record AttractionBriefDto(int Id, string Name, string? ShortDescription, string? PhotoUrl);
