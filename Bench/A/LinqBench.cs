using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class LinqBench
{
    private List<OrderDto> _orders = null!;
    private OrderDto[] _arr = null!;
    private int[] _ints = null!;

    [GlobalSetup]
    public void Setup()
    {
        _orders = Data.MakeOrders(10_000);
        _arr = _orders.ToArray();
        var r = new Random(1);
        _ints = Enumerable.Range(0, 10_000).Select(_ => r.Next(0, 1000)).ToArray();
    }

    // Per-customer net total: typical report summary shape.
    [Benchmark]
    public Dictionary<string, decimal> GroupBy_Sum() =>
        _orders.Where(b => b.Status != OrderStatus.Refunded)
             .GroupBy(b => b.CustomerId)
             .ToDictionary(g => g.Key, g => g.Sum(x => x.Total - x.Amount));

    [Benchmark]
    public List<string> Where_Select_OrderBy_Take() =>
        _orders.Where(b => b.Status == OrderStatus.Paid)
             .OrderByDescending(b => b.Total)
             .ThenBy(b => b.Id)
             .Take(50)
             .Select(b => b.CustomerId + ":" + b.Total)
             .ToList();

    [Benchmark] public decimal Sum_Decimal() => _orders.Sum(b => b.Amount);
    [Benchmark] public Dictionary<long, OrderDto> ToDictionary_ById() => _orders.ToDictionary(b => b.Id);
    [Benchmark] public int Any_Count_Array() => _arr.Count(b => b.Lines.Count > 1) + (_arr.Any(b => b.Amount > 999m) ? 1 : 0);
    [Benchmark] public int Min_Max_Int() => _ints.Min() + _ints.Max();
    [Benchmark] public int Skip_LastOrDefault() => _ints.Skip(100).LastOrDefault();
    [Benchmark] public int Foreach_IEnumerableField()
    {
        var s = 0;
        foreach (var x in _enumField ??= _ints) s += x;
        return s;
    }
    private IEnumerable<int>? _enumField;
}
