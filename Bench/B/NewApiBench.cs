using System.Text;
using System.Text.Json;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

/// <summary>Section D candidates that are cheap to measure.</summary>
[MemoryDiagnoser]
public class NewApiBench
{
    private string _padded = null!;
    private byte[] _payload = null!;
    private List<OrderDto> _orders = null!;

    [GlobalSetup]
    public void Setup()
    {
        _padded = new string(' ', 256) + "x";
        _payload = new byte[256]; new Random(2).NextBytes(_payload);
        _orders = Data.MakeOrders(20);
    }

    private static int ScalarWhitespace(ReadOnlySpan<char> s) { for (var i = 0; i < s.Length; i++) if (!char.IsWhiteSpace(s[i])) return i; return -1; }

    [Benchmark(Baseline = true)] public int FirstNonWhitespace_Loop() => ScalarWhitespace(_padded);
    [Benchmark] public int FirstNonWhitespace_IndexOfAnyExcept() => _padded.AsSpan().IndexOfAnyExcept(' ');
    [Benchmark] public string Base64_Convert() => Convert.ToBase64String(_payload);
    [Benchmark] public string Base64_Convert_Substring() => Convert.ToBase64String(_payload).TrimEnd('=');

    // HTTP log redaction shape: write a small JSON body per request with a fresh writer vs a reused one.
    [Benchmark] public int Utf8JsonWriter_New_PerCall()
    {
        var ms = new MemoryStream(512);
        using (var w = new Utf8JsonWriter(ms)) Write(w);
        return (int)ms.Length;
    }

#if NET11_0_OR_GREATER
    private Utf8JsonWriter? _reused;
    private readonly MemoryStream _ms = new(512);
#endif

    [Benchmark, Net11Only] public int Utf8JsonWriter_Reset_Reused()
    {
#if NET11_0_OR_GREATER
        _ms.SetLength(0);
        if (_reused is null) _reused = new Utf8JsonWriter(_ms); else _reused.Reset(_ms, new JsonWriterOptions());
        Write(_reused);
        _reused.Flush();
        return (int)_ms.Length;
#else
        throw new PlatformNotSupportedException();
#endif
    }

    private void Write(Utf8JsonWriter w)
    {
        w.WriteStartObject();
        w.WriteString("customer", "cust_00123");
        w.WriteNumber("amount", 12.50m);
        w.WriteString("status", "Paid");
        w.WriteStartArray("lines");
        foreach (var l in _orders[0].Lines) { w.WriteStartObject(); w.WriteString("m", l.Sku); w.WriteNumber("p", l.UnitPrice); w.WriteEndObject(); }
        w.WriteEndArray();
        w.WriteEndObject();
    }
}
