using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

/// <summary>
/// External API amount conversion shape: the API returns double, we store decimal with 2 dp.
/// .NET 11 changes the VALUE of (decimal)double, so this measures cost; Verify mode shows the values.
/// </summary>
[MemoryDiagnoser]
public class AmountConversionBench
{
    private double[] _external = null!;
    private decimal[] _amounts = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(77);
        _external = Enumerable.Range(0, 5000).Select(_ => Math.Round(r.NextDouble() * 5000, 2)).ToArray();
        _amounts = _external.Select(d => (decimal)Math.Round(d, 2)).ToArray();
    }

    [Benchmark(Baseline = true)] public decimal Cast_Then_Round()
    {
        decimal t = 0; foreach (var d in _external) t += Math.Round((decimal)d, 2, MidpointRounding.AwayFromZero); return t;
    }
    [Benchmark] public decimal ConvertToDecimal_Then_Round()
    {
        decimal t = 0; foreach (var d in _external) t += Math.Round(Convert.ToDecimal(d), 2, MidpointRounding.AwayFromZero); return t;
    }
    [Benchmark] public decimal Parse_Invariant_String()
    {
        decimal t = 0; foreach (var d in _external) t += decimal.Parse(d.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture); return t;
    }
    [Benchmark] public double Decimal_To_Double_Back() { double t = 0; foreach (var a in _amounts) t += (double)a; return t; }
}
