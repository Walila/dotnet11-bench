using System.Text.Json;
using System.Text.Json.Serialization;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class JsonBench
{
    private List<OrderDto> _orders = null!;
    private string _json = null!;
    private byte[] _utf8 = null!;
    private JsonSerializerOptions _opts = null!;

    [GlobalSetup]
    public void Setup()
    {
        _orders = Data.MakeOrders(200);
        _opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter<OrderStatus>() } };
        _json = JsonSerializer.Serialize(_orders, _opts);
        _utf8 = System.Text.Encoding.UTF8.GetBytes(_json);
    }

    [Benchmark] public string Serialize_Reflection() => JsonSerializer.Serialize(_orders, _opts);
    [Benchmark] public string Serialize_SourceGen() => JsonSerializer.Serialize(_orders, OrderJsonContext.Default.ListOrderDto);
    [Benchmark] public byte[] SerializeToUtf8_SourceGen() => JsonSerializer.SerializeToUtf8Bytes(_orders, OrderJsonContext.Default.ListOrderDto);
    [Benchmark] public List<OrderDto>? Deserialize_Reflection() => JsonSerializer.Deserialize<List<OrderDto>>(_json, _opts);
    [Benchmark] public List<OrderDto>? Deserialize_SourceGen() => JsonSerializer.Deserialize(_utf8, OrderJsonContext.Default.ListOrderDto);
}
