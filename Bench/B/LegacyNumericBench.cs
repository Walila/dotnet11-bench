using System.Globalization;
using BenchmarkDotNet.Attributes;
using Dotnet11Bench.Compat;

namespace Dotnet11Bench;

// Cost of keeping .NET 10 numeric results on .NET 11: built-in operation vs Net10Compat vs string round-trips.
// Inputs are 5000 invoice-style amounts with two decimals (as doubles, as they arrive from a double-typed source).

[MemoryDiagnoser]
public class LegacyNumericToDecimalBench
{
    private double[] _amounts = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(42);
        _amounts = Enumerable.Range(0, 5000).Select(_ => r.Next(0, 100_000_000) / 100.0).ToArray();
    }

    [Benchmark(Baseline = true)]
    public decimal Cast()
    {
        decimal t = 0;
        foreach (var d in _amounts) t += (decimal)d;
        return t;
    }

    [Benchmark]
    public decimal Net10Compat_ToDecimal()
    {
        decimal t = 0;
        foreach (var d in _amounts) t += Net10Compat.ToDecimal(d);
        return t;
    }

    [Benchmark]
    public decimal G15_Format_Parse()
    {
        decimal t = 0;
        Span<char> buf = stackalloc char[32];
        foreach (var d in _amounts)
        {
            d.TryFormat(buf, out int w, "G15", CultureInfo.InvariantCulture);
            t += decimal.Parse(buf[..w], NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        return t;
    }

    [Benchmark]
    public decimal Shortest_Format_Parse()
    {
        decimal t = 0;
        Span<char> buf = stackalloc char[32];
        foreach (var d in _amounts)
        {
            d.TryFormat(buf, out int w, "R", CultureInfo.InvariantCulture);
            t += decimal.Parse(buf[..w], NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        return t;
    }
}

[MemoryDiagnoser]
public class LegacyNumericToDoubleBench
{
    private decimal[] _amounts = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(42);
        _amounts = Enumerable.Range(0, 5000).Select(_ => new decimal(r.Next(0, 100_000_000), 0, 0, false, 2)).ToArray();
    }

    [Benchmark(Baseline = true)]
    public double Cast()
    {
        double t = 0;
        foreach (var m in _amounts) t += (double)m;
        return t;
    }

    [Benchmark]
    public double Net10Compat_ToDouble()
    {
        double t = 0;
        foreach (var m in _amounts) t += Net10Compat.ToDouble(m);
        return t;
    }
}

[MemoryDiagnoser]
public class LegacyNumericRoundBench
{
    private double[] _values = null!;
    private decimal[] _decimals = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(42);
        _values = Enumerable.Range(0, 5000).Select(_ => r.Next(0, 10_000_000) / 1000.0).ToArray();
        _decimals = _values.Select(v => decimal.Parse(v.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)).ToArray();
    }

    [Benchmark(Baseline = true)]
    public double MathRound_Double()
    {
        double t = 0;
        foreach (var v in _values) t += Math.Round(v, 2, MidpointRounding.AwayFromZero);
        return t;
    }

    [Benchmark]
    public double Net10Compat_Round()
    {
        double t = 0;
        foreach (var v in _values) t += Net10Compat.Round(v, 2, MidpointRounding.AwayFromZero);
        return t;
    }

    [Benchmark]
    public decimal MathRound_Decimal()
    {
        decimal t = 0;
        foreach (var m in _decimals) t += Math.Round(m, 2, MidpointRounding.AwayFromZero);
        return t;
    }
}
