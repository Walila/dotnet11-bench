using System.Text;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class StringBench
{
    private string _csv = null!;
    private string[] _parts = null!;
    private string _text = null!;
    private string _lower = null!;
    private string _log = null!;

    [GlobalSetup]
    public void Setup()
    {
        _parts = Enumerable.Range(0, 40).Select(i => "field" + i).ToArray();
        _csv = string.Join(',', _parts);
        _lower = "cust_00123:web:shipped:ok " + new string('x', 100);
        _text = "Request for order 1234567 on channel web by cust_00123 completed, total 12.50 EUR at 2026-12-16T10:00:00+08:00";
        _log = string.Concat(Enumerable.Repeat(_text + "\n", 20));
    }

    [Benchmark] public string[] Split_Csv() => _csv.Split(',');
    [Benchmark] public string[] Split_Csv_TrimEntries() => _csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    [Benchmark] public string Join() => string.Join(",", _parts);
    [Benchmark] public string Concat_StringArray() => string.Concat(_parts);
    [Benchmark] public string Interpolation() => $"order:{1234567L}:{"web"}:{12.50m}:{DateTime.UnixEpoch:yyyyMMdd}";
    [Benchmark] public string ToUpperInvariant() => _lower.ToUpperInvariant();
    [Benchmark] public string ToLowerInvariant() => _text.ToLowerInvariant();
    [Benchmark] public bool Contains_Ordinal() => _text.Contains("total", StringComparison.Ordinal);
    [Benchmark] public bool Contains_IgnoreCase() => _text.Contains("TOTAL 12", StringComparison.OrdinalIgnoreCase);
    [Benchmark] public int IndexOf_Char() => _text.IndexOf('+');
    [Benchmark] public int IndexOfAny() => _text.AsSpan().IndexOfAny(';', '|', '+');
    [Benchmark] public bool Equals_IgnoreCase() => string.Equals(_lower, _lower.ToUpperInvariant(), StringComparison.OrdinalIgnoreCase);
    [Benchmark] public string StringBuilder_Build()
    {
        var sb = new StringBuilder();
        for (var i = 0; i < 50; i++) sb.Append("id=").Append(i).Append(';').Append(i * 1.5m).Append('\n');
        return sb.ToString();
    }
    [Benchmark] public int Split_Lines_Count() => _log.Split('\n').Length;
    [Benchmark] public int LineSplit_Enumerate() { var n = 0; foreach (var _ in _log.AsSpan().EnumerateLines()) n++; return n; }
}
