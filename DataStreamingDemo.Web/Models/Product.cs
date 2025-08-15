namespace DataStreamingDemo.Models;

public sealed class Product
{
    public int Index { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Brand { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal? Price { get; init; }
    public string Currency { get; init; } = string.Empty;
    public int? Stock { get; init; }
    public string EAN { get; init; } = string.Empty;
    public string Colour { get; init; } = string.Empty;
    public string Size { get; init; } = string.Empty;
    public string Availability { get; init; } = string.Empty;
    public string InternalId { get; init; } = string.Empty;
}
