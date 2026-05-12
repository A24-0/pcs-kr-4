using ProductionSystem.Models;

namespace ProductionSystem.Services;

public interface IProductionCalculator
{
    double ComputeDurationMinutes(int quantity, int minutesPerUnit, float efficiencyFactor);
    DateTime ComputeEndDate(DateTime start, int quantity, int minutesPerUnit, float efficiencyFactor);
}

public class ProductionCalculator : IProductionCalculator
{
    public double ComputeDurationMinutes(int quantity, int minutesPerUnit, float efficiencyFactor)
    {
        var eff = efficiencyFactor <= 0 ? 1f : efficiencyFactor;
        return quantity * minutesPerUnit / (double)eff;
    }

    public DateTime ComputeEndDate(DateTime start, int quantity, int minutesPerUnit, float efficiencyFactor)
    {
        var minutes = ComputeDurationMinutes(quantity, minutesPerUnit, efficiencyFactor);
        return start.AddMinutes(minutes);
    }
}
