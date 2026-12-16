using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class AllocBench
{
    private sealed class Point { public int X, Y; public Point(int x, int y) { X = x; Y = y; } }
    private sealed record Money(decimal Amount, string Currency);
    private int? _nullable = 42;
    private int[] _data = null!;
    private Func<int, int> _del = null!;

    [GlobalSetup]
    public void Setup() { _data = Enumerable.Range(0, 1000).ToArray(); _del = x => x + 1; }

    [Benchmark] public int NonEscaping_Class() { var s = 0; for (var i = 0; i < 1000; i++) { var p = new Point(i, i + 1); s += p.X + p.Y; } return s; }
    [Benchmark] public decimal NonEscaping_Record() { var s = 0m; for (var i = 0; i < 1000; i++) { var m = new Money(i, "EUR"); s += m.Amount; } return s; }
    [Benchmark] public int Closure_Capture() { var s = 0; var k = _nullable!.Value; for (var i = 0; i < 1000; i++) s += Apply(x => x + k, i); return s; }
    [Benchmark] public int Delegate_Invoke() { var s = 0; for (var i = 0; i < 1000; i++) s += _del(i); return s; }
    [Benchmark] public string NullableBoxing() => Format(_nullable);
    [MethodImpl(MethodImplOptions.NoInlining)] private static string Format(object? o) => o is null ? "-" : o.ToString()!;
    [Benchmark] public bool GenericEqualityComparer() { var c = 0; for (var i = 0; i < 1000; i++) if (Eq(i, 500)) c++; return c > 0; }
    [MethodImpl(MethodImplOptions.NoInlining)] private static bool Eq<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b);
    [MethodImpl(MethodImplOptions.NoInlining)] private static int Apply(Func<int, int> f, int x) => f(x);
    [Benchmark] public int Lambda_Where_Closure() { var min = _data[10]; return _data.Where(x => x > min).Count(); }
    [Benchmark] public (int, decimal) Tuple_Return() { var (a, b) = Mk(3); return (a + 1, b); }
    [MethodImpl(MethodImplOptions.NoInlining)] private static (int, decimal) Mk(int i) => (i, i * 1.5m);
}
