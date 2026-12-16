using System.Collections.Frozen;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public class CollectionBench
{
    private string[] _keys = null!;
    private string[] _probe = null!;
    private Dictionary<string, int> _dict = null!;
    private Dictionary<string, int> _dictIc = null!;
    private FrozenDictionary<string, int> _frozen = null!;
    private Dictionary<long, decimal> _byId = null!;
    private long[] _ids = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(7);
        _keys = Enumerable.Range(0, 1000).Select(i => "SKU-" + i.ToString("D4") + "-" + r.Next(100, 999)).ToArray();
        _probe = _keys.Concat(Enumerable.Range(0, 200).Select(i => "NONE-" + i)).ToArray();
        _dict = _keys.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        _dictIc = new Dictionary<string, int>(_dict, StringComparer.OrdinalIgnoreCase);
        _frozen = _dict.ToFrozenDictionary();
        _ids = Enumerable.Range(0, 1000).Select(i => 1_000_000L + i * 3).ToArray();
        _byId = _ids.ToDictionary(i => i, i => i * 0.01m);
    }

    [Benchmark] public int Dictionary_StringLookup() { var s = 0; foreach (var k in _probe) if (_dict.TryGetValue(k, out var v)) s += v; return s; }
    [Benchmark] public int Dictionary_IgnoreCase_Lookup() { var s = 0; foreach (var k in _probe) if (_dictIc.TryGetValue(k, out var v)) s += v; return s; }
    [Benchmark] public int Frozen_StringLookup() { var s = 0; foreach (var k in _probe) if (_frozen.TryGetValue(k, out var v)) s += v; return s; }
    [Benchmark] public decimal Dictionary_LongLookup() { var s = 0m; foreach (var k in _ids) if (_byId.TryGetValue(k, out var v)) s += v; return s; }
    [Benchmark] public FrozenDictionary<string, int> ToFrozenDictionary() => _dict.ToFrozenDictionary();
    [Benchmark] public int Dictionary_BuildAndRemove()
    {
        var d = new Dictionary<long, int>();
        for (var i = 0; i < 1000; i++) d[i] = i;
        for (var i = 0; i < 1000; i += 2) d.Remove(i);
        return d.Count;
    }
    [Benchmark] public int HashSet_Contains()
    {
        var hs = new HashSet<string>(_keys, StringComparer.Ordinal);
        var c = 0; foreach (var k in _probe) if (hs.Contains(k)) c++; return c;
    }
}
