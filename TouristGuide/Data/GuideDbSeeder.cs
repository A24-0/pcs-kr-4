using Microsoft.EntityFrameworkCore;
using TouristGuide.Models;

namespace TouristGuide.Data;

public static class GuideDbSeeder
{
    private static readonly Dictionary<string, string> StoredPathUpgrades = new()
    {
        ["/images/cities/saint-petersburg.svg"] = "/images/cities/saint-petersburg.png",
        ["/images/cities/kazan.svg"] = "/images/cities/kazan.png",
        ["/images/cities/vladivostok.svg"] = "/images/cities/vladivostok.png",
        ["/images/heraldry/saint-petersburg.svg"] = "/images/heraldry/saint-petersburg.png",
        ["/images/heraldry/kazan.svg"] = "/images/heraldry/kazan.png",
        ["/images/heraldry/vladivostok.svg"] = "/images/heraldry/vladivostok.png",
        ["/images/attractions/hermitage.svg"] = "/images/attractions/hermitage.png",
        ["/images/attractions/peter-paul.svg"] = "/images/attractions/peter-paul.png",
        ["/images/attractions/kazan-kremlin.svg"] = "/images/attractions/kazan-kremlin.png",
        ["/images/attractions/russian-bridge.svg"] = "/images/attractions/russian-bridge.png",
    };

    public static async Task SeedAsync(GuideDbContext db, CancellationToken ct = default)
    {
        if (await db.Cities.AnyAsync(ct)) return;

        var cities = new List<City>
        {
            new()
            {
                Name = "Санкт-Петербург",
                Region = "Северо-Запад",
                Population = 5_384_735,
                History = "Основан Петром I в 1703 году как «окно в Европу», столица Российской империи до 1918 года.",
                CoatOfArmsUrl = "/images/heraldry/saint-petersburg.png",
                PhotoUrl = "/images/cities/saint-petersburg.png",
                Attractions =
                [
                    new Attraction
                    {
                        Name = "Эрмитаж",
                        ShortDescription = "Крупнейший художественный музей мира.",
                        History = "Основан в 1764 году по указу Екатерины II.",
                        PhotoUrl = "/images/attractions/hermitage.png",
                        OpeningHours = "11:00–18:00, выходной — понедельник",
                        VisitCost = 500
                    },
                    new Attraction
                    {
                        Name = "Петропавловская крепость",
                        ShortDescription = "Историческое ядро города на Заячьем острове.",
                        History = "Заложена 27 мая 1703 года.",
                        PhotoUrl = "/images/attractions/peter-paul.png",
                        OpeningHours = "10:00–18:00",
                        VisitCost = 450
                    }
                ]
            },
            new()
            {
                Name = "Казань",
                Region = "Поволжье",
                Population = 1_308_660,
                History = "Тысячелетний город, столица Татарстана, центр взаимодействия культур.",
                CoatOfArmsUrl = "/images/heraldry/kazan.png",
                PhotoUrl = "/images/cities/kazan.png",
                Attractions =
                [
                    new Attraction
                    {
                        Name = "Казанский Кремль",
                        ShortDescription = "Объект Всемирного наследия ЮНЕСКО.",
                        History = "Древняя крепость с многовековой историей.",
                        PhotoUrl = "/images/attractions/kazan-kremlin.png",
                        OpeningHours = "09:00–19:00",
                        VisitCost = null
                    }
                ]
            },
            new()
            {
                Name = "Владивосток",
                Region = "Дальний Восток",
                Population = 603_519,
                History = "Основан как военный пост в 1860 году, крупнейший порт Тихого океана России.",
                CoatOfArmsUrl = "/images/heraldry/vladivostok.png",
                PhotoUrl = "/images/cities/vladivostok.png",
                Attractions =
                [
                    new Attraction
                    {
                        Name = "Русский мост",
                        ShortDescription = "Вантовый мост через пролив Босфор Восточный.",
                        History = "Открыт в 2012 году.",
                        PhotoUrl = "/images/attractions/russian-bridge.png",
                        OpeningHours = "Круглосуточно",
                        VisitCost = 0
                    }
                ]
            }
        };

        db.Cities.AddRange(cities);
        await db.SaveChangesAsync(ct);
    }

    public static async Task NormalizeStoredImagePathsAsync(GuideDbContext db, CancellationToken ct = default)
    {
        var cities = await db.Cities.Include(c => c.Attractions).ToListAsync(ct);
        var changed = false;
        foreach (var c in cities)
        {
            var pu = c.PhotoUrl;
            if (Normalize(ref pu)) { c.PhotoUrl = pu; changed = true; }
            var cu = c.CoatOfArmsUrl;
            if (Normalize(ref cu)) { c.CoatOfArmsUrl = cu; changed = true; }
            foreach (var a in c.Attractions)
            {
                var au = a.PhotoUrl;
                if (Normalize(ref au)) { a.PhotoUrl = au; changed = true; }
            }
        }

        if (changed)
            await db.SaveChangesAsync(ct);
    }

    private static bool Normalize(ref string? url)
    {
        if (string.IsNullOrEmpty(url)) return false;
        var u = url;
        if (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            u.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            url = null;
            return true;
        }

        if (StoredPathUpgrades.TryGetValue(u, out var b))
        {
            url = b;
            return true;
        }

        return false;
    }
}
