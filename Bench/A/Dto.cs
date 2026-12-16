using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dotnet11Bench;

public enum OrderStatus { Pending, Paid, Cancelled, Refunded }

public sealed class LineDto
{
    public string Sku { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal UnitPrice { get; set; }
}

public sealed class OrderDto
{
    public long Id { get; set; }
    public string CustomerId { get; set; } = "";
    public string Channel { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Total { get; set; }
    public decimal TaxRate { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter<OrderStatus>))]
    public OrderStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ShippedAt { get; set; }
    public List<LineDto> Lines { get; set; } = new();
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(List<OrderDto>))]
[JsonSerializable(typeof(OrderStatus))]
public partial class OrderJsonContext : JsonSerializerContext { }

public static class Data
{
    public static List<OrderDto> MakeOrders(int n, int seed = 42)
    {
        var rng = new Random(seed);
        var channels = new[] { "web", "mobile", "pos", "partner", "batch", "api" };
        var list = new List<OrderDto>(n);
        var t0 = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(8));
        for (var i = 0; i < n; i++)
        {
            var amount = Math.Round((decimal)rng.Next(1, 100000) / 100m, 2);
            var rate = Math.Round((decimal)rng.Next(0, 5000) / 100m, 2);
            var order = new OrderDto
            {
                Id = 1_000_000 + i,
                CustomerId = "cust_" + rng.Next(1, 500).ToString("D5"),
                Channel = channels[rng.Next(channels.Length)],
                Amount = amount,
                TaxRate = rate,
                Total = Math.Round(amount * rate, 2),
                Status = (OrderStatus)rng.Next(0, 4),
                CreatedAt = t0.AddSeconds(i * 7),
                ShippedAt = i % 5 == 0 ? null : t0.AddSeconds(i * 7 + 3),
            };
            var lines = rng.Next(1, 4);
            for (var l = 0; l < lines; l++)
                order.Lines.Add(new LineDto { Sku = "m" + rng.Next(1, 20), Category = "s" + rng.Next(1, 5), UnitPrice = Math.Round((decimal)rng.Next(101, 900) / 100m, 2) });
            list.Add(order);
        }
        return list;
    }
}
