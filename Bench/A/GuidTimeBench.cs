using System.Globalization;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class GuidTimeBench
{
    private Guid _g = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
    private DateTime _dt = new(2026, 12, 16, 10, 30, 45, DateTimeKind.Utc);
    private DateTimeOffset _dto = new(2026, 12, 16, 10, 30, 45, TimeSpan.FromHours(8));
    private const string Iso = "2026-12-16T10:30:45.0000000+08:00";

    [Benchmark] public Guid Guid_NewGuid() => Guid.NewGuid();
    [Benchmark] public string Guid_ToString_N() => _g.ToString("N");
    [Benchmark] public string Guid_ToString_D() => _g.ToString();
    [Benchmark] public Guid Guid_Parse() => Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
    [Benchmark] public DateTime DateTime_Now() => DateTime.Now;
    [Benchmark] public DateTime DateTime_UtcNow() => DateTime.UtcNow;
    [Benchmark] public DateTimeOffset DateTimeOffset_Now() => DateTimeOffset.Now;
    [Benchmark] public string DateTime_Custom() => _dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    [Benchmark] public string DateTime_G_Invariant() => _dt.ToString("G", CultureInfo.InvariantCulture);
    [Benchmark] public string DateTimeOffset_O() => _dto.ToString("O", CultureInfo.InvariantCulture);
    [Benchmark] public DateTimeOffset DateTimeOffset_ParseIso() => DateTimeOffset.Parse(Iso, CultureInfo.InvariantCulture);
    [Benchmark] public DateTime TimeZone_ConvertFromUtc() => TimeZoneInfo.ConvertTimeFromUtc(_dt, TimeZoneInfo.Local);
    [Benchmark] public DateTime TimeZone_Taipei() => TimeZoneInfo.ConvertTimeFromUtc(_dt, TaipeiTz);
    private static readonly TimeZoneInfo TaipeiTz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Taipei");
}
