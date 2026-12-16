#!/usr/bin/env python3
"""Turn BenchmarkDotNet *-report-full.json files into Markdown comparison tables (net10 vs net11)."""
import glob, json, os, re, sys

root = sys.argv[1] if len(sys.argv) > 1 else "results/main/results"
BASELINES = {  # group B: old pattern, compared on the same runtime
    "TimeoutBench": "WhenAny_Delay_AlreadyCompleted", "JoinBench": "LeftJoin_Manual_GroupJoin",
    "SortBench": "Span_Sort_Lambda", "CollectionExprBench": "List_Spread_Default",
    "NewApiBench": "FirstNonWhitespace_Loop", "AmountConversionBench": "Cast_Then_Round",
}
GROUP_B = set(BASELINES)

def fmt_t(ns):
    for unit, k in (("s", 1e9), ("ms", 1e6), ("us", 1e3)):
        if ns >= k: return f"{ns / k:.2f} {unit}"
    return f"{ns:.2f} ns"

def fmt_b(b):
    if b is None: return "-"
    if b == 0: return "0 B"
    if b >= 1024 * 1024: return f"{b / 1048576:.2f} MB"
    if b >= 1024: return f"{b / 1024:.2f} KB"
    return f"{b} B"

def load():
    rows = {}  # (class, method, params) -> {job: dict}
    for f in sorted(glob.glob(os.path.join(root, "*-report-full.json"))):
        d = json.load(open(f))
        for b in d["Benchmarks"]:
            m = re.search(r": (net10|net11|net11-runtime-async)\(", b["DisplayInfo"])
            if not m or not b.get("Statistics"): continue
            s = b["Statistics"]
            rows.setdefault((b["Type"], b["Method"], b["Parameters"] or ""), {})[m.group(1)] = {
                "mean": s["Mean"], "sd": s["StandardDeviation"], "err": s["ConfidenceInterval"]["Margin"],
                "alloc": (b.get("Memory") or {}).get("BytesAllocatedPerOperation")}
    return rows

def cell(r):
    return "-" if r is None else f"{fmt_t(r['mean'])} (±{fmt_t(r['err'])}, sd {fmt_t(r['sd'])})"

def main():
    rows = load()
    classes = sorted({k[0] for k in rows})
    for c in classes:
        print(f"\n### {c}\n")
        grp_b = c in GROUP_B
        hdr = "| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |"
        if grp_b: hdr += " vs baseline (net10) | vs baseline (net11) |"
        print(hdr); print("|" + "---|" * (hdr.count("|") - 1))
        for k in [k for k in rows if k[0] == c]:
            r = rows[k]; a, b = r.get("net10"), r.get("net11")
            name = k[1] + (f" [{k[2]}]" if k[2] else "")
            ratio = "-"
            if a and b:
                x = b["mean"] / a["mean"]
                sig = abs(b["mean"] - a["mean"]) > a["err"] + b["err"] and abs(x - 1) > 0.03
                ratio = f"{x:.2f}" + (" *" if sig else "")
            line = f"| {name} | {cell(a)} | {fmt_b(a and a['alloc'])} | {cell(b)} | {fmt_b(b and b['alloc'])} | {ratio} |"
            if grp_b:
                base = rows.get((k[0], BASELINES[c], k[2]), {})
                for j in ("net10", "net11"):
                    cur, bs = r.get(j), base.get(j)
                    line += f" {cur['mean'] / bs['mean']:.2f} |" if cur and bs else " - |"
            print(line)
    print("\n`*` = |difference| larger than the sum of both 99.9% error margins and more than 3%.")

main()
