using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

[MemoryDiagnoser]
public partial class RegexBench
{
    private const string Pattern = @"^[A-Za-z0-9_]{4,20}$";
    private const string RefPattern = @"^(ORD|INV|REF)-\d{8}-[A-Z]{3}$";
    private const string UrlPattern = @"(http|https)://[a-z0-9.\-]+/";

    private static readonly Regex Interp = new(Pattern);
    private static readonly Regex Comp = new(Pattern, RegexOptions.Compiled);
    private static readonly Regex RefComp = new(RefPattern, RegexOptions.Compiled);
    private static readonly Regex UrlInterp = new(UrlPattern, RegexOptions.IgnoreCase);
    private static readonly Regex UrlComp = new(UrlPattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);

    [GeneratedRegex(Pattern)] private static partial Regex GenName();
    [GeneratedRegex(RefPattern)] private static partial Regex GenRef();
    [GeneratedRegex(UrlPattern, RegexOptions.IgnoreCase)] private static partial Regex GenUrl();

    private string[] _names = null!;
    private string[] _refs = null!;
    private string _page = null!;

    [GlobalSetup]
    public void Setup()
    {
        var r = new Random(3);
        _names = Enumerable.Range(0, 200).Select(i => i % 4 == 0 ? "bad name!" + i : "cust_" + r.Next(1000, 99999)).ToArray();
        _refs = Enumerable.Range(0, 200).Select(i => i % 3 == 0 ? "ORD-" + r.Next(10000000, 99999999) + "-ABC" : "XXX-" + i).ToArray();
        _page = string.Concat(Enumerable.Repeat("lorem ipsum dolor sit amet, consectetur adipiscing elit. ", 80)) + "visit https://example.com/path now";
    }

    private static int Count(Regex rx, string[] a) { var c = 0; foreach (var s in a) if (rx.IsMatch(s)) c++; return c; }

    [Benchmark] public int Name_Interpreted() => Count(Interp, _names);
    [Benchmark] public int Name_Compiled() => Count(Comp, _names);
    [Benchmark] public int Name_Generated() => Count(GenName(), _names);
    [Benchmark] public int Ref_Compiled() => Count(RefComp, _refs);
    [Benchmark] public int Ref_Generated() => Count(GenRef(), _refs);
    [Benchmark] public bool Url_Search_Interpreted() => UrlInterp.IsMatch(_page);
    [Benchmark] public bool Url_Search_Compiled() => UrlComp.IsMatch(_page);
    [Benchmark] public bool Url_Search_Generated() => GenUrl().IsMatch(_page);
}
