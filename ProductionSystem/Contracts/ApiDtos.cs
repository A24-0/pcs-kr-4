using System.Text.Json.Serialization;

namespace ProductionSystem.Contracts;

public record MaterialCreateDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("unit")] string Unit,
    [property: JsonPropertyName("min_stock")] decimal MinStock);

public record StockUpdateDto([property: JsonPropertyName("amount")] decimal Amount);

public record ProductCreateDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("prod_time")] int ProdTime,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("description")] string? Description = null,
    [property: JsonPropertyName("specifications")] string? Specifications = null);

public record LineStatusDto([property: JsonPropertyName("status")] string Status);

public record OrderCreateDto(
    [property: JsonPropertyName("product_id")] int ProductId,
    [property: JsonPropertyName("quantity")] int Quantity,
    [property: JsonPropertyName("line_id")] int? LineId);

public record OrderProgressDto([property: JsonPropertyName("percent")] int Percent);

public record ProductionCalcDto(
    [property: JsonPropertyName("product_id")] int ProductId,
    [property: JsonPropertyName("quantity")] int Quantity);

public record OrderRescheduleDto([property: JsonPropertyName("estimated_end")] DateTime EstimatedEnd);

public record LineEfficiencyDto([property: JsonPropertyName("efficiency")] float Efficiency);
