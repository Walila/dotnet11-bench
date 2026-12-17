using System.Globalization;

namespace Dotnet11Bench;

/// <summary>Group D: correctness side-by-side. Same output format on both runtimes; diff the two.</summary>
public static class Verify
{
    public static void Run()
    {
        var ci = CultureInfo.InvariantCulture;
        Console.WriteLine($"runtime: {Environment.Version} ({System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription})");
        double d123 = double.Parse("1.23", ci);
        double d01 = double.Parse("0.1", ci);
        double d007 = double.Parse("0.07", ci);
        double r655 = double.Parse("655.925", ci);
        Console.WriteLine($"(decimal)1.23d (variable)            = {(decimal)d123}");
        Console.WriteLine($"(decimal)0.1 (constant)              = {(decimal)0.1}");
        Console.WriteLine($"(decimal)0.1d (variable)             = {(decimal)d01}");
        Console.WriteLine($"Convert.ToDecimal(0.07d)             = {Convert.ToDecimal(d007)}");
        Console.WriteLine($"Math.Round(655.925d,2,AwayFromZero)  = {Math.Round(r655, 2, MidpointRounding.AwayFromZero).ToString(ci)}");
        Console.WriteLine($"Math.Round(655.925d,2)  (even)       = {Math.Round(r655, 2).ToString(ci)}");
        Console.WriteLine($"Math.Round(655.925m,2,AwayFromZero)  = {Math.Round(655.925m, 2, MidpointRounding.AwayFromZero)}");
        Console.WriteLine($"Math.Round(2.675d,2,AwayFromZero)    = {Math.Round(double.Parse("2.675", ci), 2, MidpointRounding.AwayFromZero).ToString(ci)}");
        Console.WriteLine($"Math.Round(1.005d,2,AwayFromZero)    = {Math.Round(double.Parse("1.005", ci), 2, MidpointRounding.AwayFromZero).ToString(ci)}");
        Console.WriteLine($"Math.Round(0.285d,2,AwayFromZero)    = {Math.Round(double.Parse("0.285", ci), 2, MidpointRounding.AwayFromZero).ToString(ci)}");
        Console.WriteLine($"(decimal)(1.1d*3d)                   = {(decimal)(double.Parse("1.1", ci) * 3d)}");
        Console.WriteLine($"Math.Round((decimal)(19.99d*3d),2)   = {Math.Round((decimal)(double.Parse("19.99", ci) * 3d), 2, MidpointRounding.AwayFromZero)}");
        Console.WriteLine($"decimal.Parse(\"1.23\")                = {decimal.Parse("1.23", ci)}");
        Console.WriteLine($"1.23m * 1.07m                        = {1.23m * 1.07m}");

        Try("DateTime.Parse(\"2026-09-11T24:00\")", () => DateTime.Parse("2026-09-11T24:00", ci).ToString("O", ci));
        Try("DateTime.Parse(\"2026-09-11 24:00:00\")", () => DateTime.Parse("2026-09-11 24:00:00", ci).ToString("O", ci));
        Try("DateTime.Parse(\"2026-09-11T24:00:01\")", () => DateTime.Parse("2026-09-11T24:00:01", ci).ToString("O", ci));
        Try("DateTimeOffset.Parse(\"2026-09-11T24:00:00+08:00\")", () => DateTimeOffset.Parse("2026-09-11T24:00:00+08:00", ci).ToString("O", ci));
        Try("TimeOnly.Parse(\"24:00\")", () => TimeOnly.Parse("24:00", ci).ToString("O", ci));
        Try("TimeOnly.Parse(\"23:59\")", () => TimeOnly.Parse("23:59", ci).ToString("O", ci));
        Try("DateTime.ParseExact(\"2026-09-11 24:00\",\"yyyy-MM-dd HH:mm\")", () => DateTime.ParseExact("2026-09-11 24:00", "yyyy-MM-dd HH:mm", ci).ToString("O", ci));

        Compat.Net10CompatCheck.Run();
    }

    private static void Try(string label, Func<string> f)
    {
        string r;
        try { r = f(); } catch (Exception e) { r = e.GetType().Name; }
        Console.WriteLine($"{label,-60} = {r}");
    }
}
