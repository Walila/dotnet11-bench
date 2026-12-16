using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class SpanBench
{
    private int[] _a = null!;
    private byte[] _bytes = null!;

    [GlobalSetup]
    public void Setup() { var r = new Random(5); _a = Enumerable.Range(0, 4096).Select(_ => r.Next(0, 1000)).ToArray(); _bytes = new byte[4096]; r.NextBytes(_bytes); }

    [Benchmark] public long Array_For() { long s = 0; var a = _a; for (var i = 0; i < a.Length; i++) s += a[i]; return s; }
    [Benchmark] public long Span_For() { long s = 0; var a = _a.AsSpan(); for (var i = 0; i < a.Length; i++) s += a[i]; return s; }
    [Benchmark] public long Array_Foreach() { long s = 0; foreach (var x in _a) s += x; return s; }
    [Benchmark] public long Adjacent_Pairs() { long s = 0; var a = _a; for (var i = 0; i < a.Length - 1; i++) s += a[i] * a[i + 1]; return s; }
    [Benchmark] public long Reverse_Index() { long s = 0; var a = _a; for (var i = a.Length - 1; i >= 0; i--) s += a[i]; return s; }
    [Benchmark] public int FixedIndex_Reads() { var a = _a; return a[0] + a[1] + a[2] + a[3] + a[4] + a[5] + a[6] + a[7] + a[8] + a[9] + a[10] + a[11]; }
    [Benchmark] public int Slice_Window() { var s = 0; var a = _a.AsSpan(); for (var i = 0; i + 16 <= a.Length; i += 16) { var w = a.Slice(i, 16); foreach (var x in w) s += x; } return s; }
    [Benchmark] public int Span_IndexOf() => _a.AsSpan().IndexOf(-1) + _a.AsSpan().LastIndexOf(2000);
    [Benchmark] public bool Span_SequenceEqual() => _bytes.AsSpan(0, 2048).SequenceEqual(_bytes.AsSpan(2048, 2048));
    [Benchmark] public int Checked_Sum() { var s = 0; checked { foreach (var x in _a) s += x; } return s; }
    [Benchmark] public int Array_Copy_Sort() { var c = new int[512]; Array.Copy(_a, c, 512); Array.Sort(c); return c[0]; }
}
