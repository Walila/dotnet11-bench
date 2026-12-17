using System.Globalization;

namespace Dotnet11Bench.Compat;

/// <summary>
/// Equivalence check for <see cref="Net10Compat"/>, printed by --verify.
/// On net10.0 the helper must equal the built-in operation on every input (mismatches = 0).
/// On net11.0 the helper's digest must equal the built-in digest printed on net10.0; the built-in mismatch count
/// shows how many inputs .NET 11 changes. Inputs come from a fixed SplitMix64 stream, so both runtimes see the same values.
/// </summary>
public static class Net10CompatCheck
{
    public static void Run()
    {
        Console.WriteLine();
        Console.WriteLine("Net10Compat equivalence (digest of built-in on net10.0 must equal digest of helper on net11.0)");
        Report("double -> decimal (random magnitudes)", 2_000_000, i => RandomDouble(i), d => Bits((decimal)d), d => Bits(Net10Compat.ToDecimal(d)));
        Report("double -> decimal (k/100, k <= 10^6)", 1_000_001, i => i / 100.0, d => Bits((decimal)d), d => Bits(Net10Compat.ToDecimal(d)));
        Report("float -> decimal (random bits, |x| < 2^96)", 2_000_000, i => RandomFloat(i), f => Bits((decimal)f), f => Bits(Net10Compat.ToDecimal(f)));
        Report("decimal -> double (random)", 2_000_000, i => RandomDecimal(i), m => ((ulong)BitConverter.DoubleToInt64Bits((double)m), 0UL), m => ((ulong)BitConverter.DoubleToInt64Bits(Net10Compat.ToDouble(m)), 0UL));
        Report("Math.Round(x.xx5, 2, AwayFromZero), x.xx5 < 10^4", 10_000_000, i => i / 1000.0,
            d => ((ulong)BitConverter.DoubleToInt64Bits(Math.Round(d, 2, MidpointRounding.AwayFromZero)), 0UL),
            d => ((ulong)BitConverter.DoubleToInt64Bits(Net10Compat.Round(d, 2, MidpointRounding.AwayFromZero)), 0UL));
        Report("Math.Round(random, 0..15, ToEven)", 2_000_000, i => (RandomDouble(i), (int)(Mix((ulong)i + 7) % 16)),
            x => ((ulong)BitConverter.DoubleToInt64Bits(Math.Round(x.Item1, x.Item2)), 0UL),
            x => ((ulong)BitConverter.DoubleToInt64Bits(Net10Compat.Round(x.Item1, x.Item2)), 0UL));
    }

    private static void Report<T>(string name, long count, Func<long, T> input, Func<T, (ulong, ulong)> builtin, Func<T, (ulong, ulong)> helper)
    {
        ulong hb = 0, hh = 0;
        long mismatches = 0;
        for (long i = 0; i < count; i++)
        {
            var x = input(i);
            var b = builtin(x);
            var h = helper(x);
            if (b != h) mismatches++;
            hb = Mix(hb ^ b.Item1) + b.Item2;
            hh = Mix(hh ^ h.Item1) + h.Item2;
        }
        Console.WriteLine($"  {name,-52} n={count,10}  built-in!=helper: {mismatches,9}  digest built-in={hb:x16} helper={hh:x16}");
    }

    private static (ulong, ulong) Bits(decimal m)
    {
        Span<int> b = stackalloc int[4];
        decimal.GetBits(m, b);
        return ((uint)b[0] | ((ulong)(uint)b[1] << 32), (uint)b[2] | ((ulong)(uint)b[3] << 32));
    }

    private static double RandomDouble(long i)
    {
        ulong r = Mix((ulong)i * 0x9E3779B97F4A7C15UL + 1);
        int exp = (int)(Mix((ulong)i + 3) % 191) - 94;   // ~1e-28 .. 7.9e28, both signs
        return BitConverter.UInt64BitsToDouble((r >> 12) | ((ulong)(exp + 1022) << 52) | ((r & 1) << 63));
    }

    private static float RandomFloat(long i)
    {
        ulong r = Mix((ulong)i * 0x9E3779B97F4A7C15UL + 5);
        uint exp = (uint)(Mix((ulong)i + 11) % 223);
        return BitConverter.UInt32BitsToSingle((uint)(r & 0x807FFFFF) | (exp << 23));
    }

    private static decimal RandomDecimal(long i)
    {
        ulong a = Mix((ulong)i * 0x9E3779B97F4A7C15UL + 13), b = Mix(a);
        int bitsLen = (int)(b % 96) + 1;
        UInt128 mant = ((UInt128)a << 64 | Mix(b)) & ((UInt128.One << bitsLen) - 1);
        return new decimal((int)(uint)mant, (int)(uint)(mant >> 32), (int)(uint)(mant >> 64), (a & 1) != 0, (byte)(b % 29));
    }

    private static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
