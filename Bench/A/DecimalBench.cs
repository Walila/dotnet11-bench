using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class DecimalBench
{
    private decimal[] _amounts = null!;
    private decimal[] _rates = null!;
    private double[] _doubles = null!;
    private string[] _strings = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(11);
        _amounts = Enumerable.Range(0, 10_000).Select(_ => Math.Round((decimal)r.Next(1, 1_000_000) / 100m, 2)).ToArray();
        _rates = Enumerable.Range(0, 10_000).Select(_ => Math.Round((decimal)r.Next(100, 100_000) / 100m, 2)).ToArray();
        _doubles = _amounts.Select(s => (double)s * 1.07).ToArray();
        _strings = _amounts.Take(1000).Select(s => s.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    }

    [Benchmark] public decimal Total_Round2()
    {
        decimal t = 0;
        for (var i = 0; i < _amounts.Length; i++) t += Math.Round(_amounts[i] * _rates[i], 2, MidpointRounding.AwayFromZero);
        return t;
    }

    [Benchmark] public decimal Total_Round8()
    {
        decimal t = 0;
        for (var i = 0; i < _amounts.Length; i++) t += Math.Round(_amounts[i] / _rates[i], 8, MidpointRounding.ToZero);
        return t;
    }

    [Benchmark] public decimal Add_Sub_Compare()
    {
        decimal bal = 1_000_000m;
        for (var i = 0; i < _amounts.Length; i++)
        {
            if (bal >= _amounts[i]) bal -= _amounts[i]; else bal += _rates[i];
        }
        return bal;
    }

    // Behaviour changed in .NET 11 (exact conversion); check cost as well as value.
    [Benchmark] public decimal FromDouble()
    {
        decimal t = 0;
        foreach (var d in _doubles) t += (decimal)d;
        return t;
    }

    [Benchmark] public double ToDouble()
    {
        double t = 0;
        foreach (var d in _amounts) t += (double)d;
        return t;
    }

    [Benchmark] public decimal Parse() { decimal t = 0; foreach (var s in _strings) t += decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture); return t; }
    [Benchmark] public int ToString_Decimal() { var n = 0; foreach (var d in _amounts.AsSpan(0, 1000)) n += d.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Length; return n; }
    [Benchmark] public double Round_Double() { double t = 0; foreach (var d in _doubles) t += Math.Round(d, 2, MidpointRounding.AwayFromZero); return t; }
}
