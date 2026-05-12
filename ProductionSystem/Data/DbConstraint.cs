using Microsoft.EntityFrameworkCore;

namespace ProductionSystem.Data;

public static class DbConstraint
{
    public static bool IsUniqueViolation(DbUpdateException ex)
    {
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase);
    }
}
