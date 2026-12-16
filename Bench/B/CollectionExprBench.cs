using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

/// <summary>C# 15 collection expression arguments: with(capacity) / with(comparer).</summary>
[MemoryDiagnoser]
public class CollectionExprBench
{
    private string[] _values = null!;

    [Params(8, 1000)] public int N;

    [GlobalSetup] public void Setup() => _values = Enumerable.Range(0, N).Select(i => "v" + i).ToArray();

    [Benchmark(Baseline = true)] public List<string> List_Spread_Default() => [.. _values];
    [Benchmark] public List<string> List_NewCapacity_AddRange() { var l = new List<string>(_values.Length * 2); l.AddRange(_values); return l; }
    [Benchmark] public List<string> List_ToList() => _values.ToList();
    [Benchmark] public HashSet<string> HashSet_Ctor_Comparer() { var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var v in _values) s.Add(v); return s; }
#if NET11_0_OR_GREATER
    [Benchmark, Net11Only] public List<string> List_With_Capacity() => [with(capacity: _values.Length * 2), .. _values];
    [Benchmark, Net11Only] public HashSet<string> HashSet_With_Comparer() => [with(StringComparer.OrdinalIgnoreCase), .. _values];
#else
    [Benchmark, Net11Only] public List<string> List_With_Capacity() => throw new PlatformNotSupportedException();
    [Benchmark, Net11Only] public HashSet<string> HashSet_With_Comparer() => throw new PlatformNotSupportedException();
#endif
}
