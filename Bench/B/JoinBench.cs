using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class JoinBench
{
    public sealed record Product(string Code, string Name);
    public sealed record Category(string Code, string ProductCode);

    private List<Category> _categories = null!;
    private List<Product> _products = null!;
    private Dictionary<string, decimal> _a = null!;
    private Dictionary<string, decimal> _b = null!;

    [Params(100, 5000)] public int N;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(9);
        _products = Enumerable.Range(0, N / 2).Select(i => new Product("g" + i, "Product " + i)).ToList();
        _categories = Enumerable.Range(0, N).Select(i => new Category("p" + i, "g" + r.Next(0, N))).ToList(); // about half have no counterpart
        _a = Enumerable.Range(0, N).ToDictionary(i => "c" + i, i => (decimal)i);
        _b = Enumerable.Range(N / 2, N).ToDictionary(i => "c" + i, i => (decimal)i);
    }

    [Benchmark(Baseline = true)]
    public int LeftJoin_Manual_GroupJoin()
    {
        var q = _categories.GroupJoin(_products, p => p.ProductCode, g => g.Code, (p, gs) => new { p, gs })
                          .SelectMany(x => x.gs.DefaultIfEmpty(), (x, g) => (x.p, g));
        var n = 0; foreach (var (p, g) in q) n += g is null ? 0 : 1; return n;
    }

    [Benchmark]
    public int LeftJoin_Enumerable_Selector()
    {
        // The result-selector overload (present since .NET 10).
        var q = Enumerable.LeftJoin(_categories, _products, p => p.ProductCode, g => g.Code, (p, g) => (p, g));
        var n = 0; foreach (var (p, g) in q) n += g is null ? 0 : 1; return n;
    }

    [Benchmark, Net11Only]
    public int LeftJoin_Enumerable_Tuple()
    {
#if NET11_0_OR_GREATER
        // The tuple-returning overload (new in .NET 11).
        var n = 0; foreach (var (p, g) in _categories.LeftJoin(_products, p => p.ProductCode, g => g.Code)) n += g is null ? 0 : 1; return n;
#else
        throw new PlatformNotSupportedException();
#endif
    }

    [Benchmark]
    public decimal FullJoin_Manual_UnionKeys()
    {
        decimal t = 0;
        foreach (var k in _a.Keys.Union(_b.Keys))
        {
            _a.TryGetValue(k, out var x); _b.TryGetValue(k, out var y); t += x + y;
        }
        return t;
    }

    [Benchmark, Net11Only]
    public decimal FullJoin_Enumerable()
    {
#if NET11_0_OR_GREATER
        decimal t = 0;
        foreach (var (x, y) in _a.FullJoin(_b, p => p.Key, p => p.Key)) t += x.Value + y.Value;
        return t;
#else
        throw new PlatformNotSupportedException();
#endif
    }
}
