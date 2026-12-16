using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class SortBench
{
    private sealed class DescComparerClass : IComparer<int> { public int Compare(int a, int b) => b.CompareTo(a); }
    private readonly struct DescComparerStruct : IComparer<int> { public int Compare(int a, int b) => b.CompareTo(a); }
    private sealed class DecimalDesc : IComparer<decimal> { public int Compare(decimal a, decimal b) => b.CompareTo(a); }
    private readonly struct DecimalDescStruct : IComparer<decimal> { public int Compare(decimal a, decimal b) => b.CompareTo(a); }

    private int[] _src = null!;
    private decimal[] _dsrc = null!;
    private int[] _w = null!;
    private decimal[] _dw = null!;

    [Params(64, 2048)] public int N;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(21);
        _src = Enumerable.Range(0, N).Select(_ => r.Next()).ToArray();
        _dsrc = _src.Select(x => x / 100m).ToArray();
        _w = new int[N]; _dw = new decimal[N];
    }

    [IterationSetup] public void Reset() { _src.CopyTo(_w, 0); _dsrc.CopyTo(_dw, 0); }

    [Benchmark(Baseline = true)] public int Span_Sort_Lambda() { _w.AsSpan().Sort((a, b) => b.CompareTo(a)); return _w[0]; }
    [Benchmark] public int Array_Sort_ClassComparer() { Array.Sort(_w, new DescComparerClass()); return _w[0]; }
    [Benchmark] public int Span_Sort_ClassComparer() { _w.AsSpan().Sort(new DescComparerClass()); return _w[0]; }
    [Benchmark] public int Span_Sort_StructComparer() { _w.AsSpan().Sort(new DescComparerStruct()); return _w[0]; }
    [Benchmark] public decimal Decimal_Array_Sort_ClassComparer() { Array.Sort(_dw, new DecimalDesc()); return _dw[0]; }
    [Benchmark] public decimal Decimal_Span_Sort_StructComparer() { _dw.AsSpan().Sort(new DecimalDescStruct()); return _dw[0]; }
    [Benchmark] public decimal Decimal_LinqOrderByDescending() { return _dw.OrderByDescending(x => x).First(); }
}
