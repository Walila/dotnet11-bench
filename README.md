# dotnet11-bench：.NET 10 與 .NET 11 的寫法對照基準測試

用 BenchmarkDotNet 比較同一份程式碼在 .NET 10 與 .NET 11 上的效能，並量測 .NET 11 / C# 15 帶來的「改寫候選」。本專案只比較程式寫法（JSON、LINQ、字串、Regex、decimal、async 等），範例資料都是中性的訂單／商品情境。

> 重要：所有數字來自「同一台機器、同一個 session、單次執行」（WSL2、16 邏輯核心、環境有雜訊）。請只看相對關係（net11 / net10），不要拿絕對數字當規格。超過 20% 的重點項目另外重跑過一次，兩次結果都列在下方。

## 環境

- 機器：AMD Ryzen 9 PRO 7940HS（8 核 16 執行緒），WSL2，Linux 6.6，30 GB 記憶體；JIT 回報 x86-64-v4。
- SDK：11.0.101（`global.json` 鎖定）。Runtime：.NET 10.0.16 與 .NET 11.0.1。
- BenchmarkDotNet：0.16.0-preview.2。**0.15.8（目前穩定版）沒有 net11.0 的 RuntimeMoniker**（`DotNetSdkValidator` 對未知 moniker 會丟 `NotImplementedException`），所以使用 0.16 preview，它內建 `CoreRuntime.Core11_0`。
- 每個 job：5 次 warmup、20 次量測、每次約 250 ms；`[MemoryDiagnoser]` 開啟。表中 Error 是 99.9% 信賴區間的半寬，StdDev 是標準差。
- 整套（269 個 benchmark 案例，兩個 runtime）約 42 分鐘。

## 隔離的工具鏈（不動機器上的 SDK）

SDK 與 runtime 安裝在專案內的 `.dotnet/`（已加入 `.gitignore`），用官方腳本安裝：

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
bash dotnet-install.sh --install-dir ./.dotnet --version 11.0.101
bash dotnet-install.sh --install-dir ./.dotnet --runtime dotnet --channel 10.0   # .NET 10 runtime（10.0.16）
```

`bench.sh` 會把 `DOTNET_ROOT` 與 `PATH` 指到 `.dotnet/` 再執行，不會碰到 `~/.dotnet` 或系統上其他 SDK。

## 如何執行

```bash
./bench.sh                           # 全部（group A + B），net10 與 net11 各跑一次，約 40 分鐘
./bench.sh --filter '*JsonBench*'    # 任何 BenchmarkDotNet 參數都會直接傳入
./bench.sh --rtasync                 # group C：以 runtime-async=on 編譯的 net11.0 版本
./bench.sh --verify                  # group D：行為對照（不是計時）
python3 scripts/make_tables.py results/main/results   # 把 JSON 結果轉成本文的表格
```

### 從 IDE（Rider／Visual Studio）直接執行

開 `dotnet11-bench.slnx`，直接 Run `Bench` 或 `RtAsync` 就可以：

- 不帶參數時，BenchmarkDotNet 會在執行視窗列出所有 benchmark 類別，輸入編號（或 `*` 全跑）後開始；跑完在同一個視窗印出結果表。要固定只跑某一個，在 Run configuration 的 Program arguments 填 `--filter '*JsonBench*'`；`Bench` 要看行為對照就填 `--verify`。
- 每個 job 一律用專案內的 `.dotnet/`（`Bench/Shared/RepoToolchain.cs`）建置與執行，所以 IDE 用哪一個 SDK 啟動都沒關係，net10 與 net11 兩個 runtime 都量得到；前提是 `.dotnet/` 已照上面的步驟裝好（沒裝時退回 PATH 上的 `dotnet`，那台機器要自己有 SDK 11.0.101 與 .NET 10 runtime）。
- 結果一律寫到 repo 根目錄的 `results/main`（`Bench`）與 `results/rtasync`（`RtAsync`），不會散在 `bin/` 底下。
- `Bench` 的第一個目標框架是 `net11.0`，IDE 預設就用它啟動；Debug 組態也可以跑（專案已開最佳化），但不要用「Debug（附加偵錯器）」模式跑，數字會失真。

專案結構：

| 路徑 | 內容 |
|---|---|
| `Bench/A/` | group A：同一份程式碼、兩個 runtime 比較 |
| `Bench/B/` | group B：舊寫法與新寫法比較（只能在 net11 上跑的案例在 net10 job 會被過濾掉） |
| `Bench/Shared/AsyncChain.cs` | 三層 async 呼叫鏈，同時被 `Bench` 與 `RtAsync` 專案編譯 |
| `RtAsync/` | group C：同一份原始碼，加上 `<Features>runtime-async=on</Features>`，只編 net11.0 |
| `Bench/Verify.cs` | group D：`--verify` 模式 |

只能在 net11 用的 API 與語法（`with(...)`、`Enumerable.FullJoin`、tuple 版 `LeftJoin`、`Utf8JsonWriter.Reset(Stream, options)`）以 `#if NET11_0_OR_GREATER` 包住，net10 上留空殼並標 `[Net11Only]`，由 `Program.cs` 的過濾器從 net10 job 排除（表中該欄顯示 `-`）。

## 怎麼讀表

- 每格是 `Mean (±Error, sd StdDev)`；`Alloc` 是每次操作配置的託管記憶體。
- `net11/net10` 欄：小於 1 表示 net11 較快。標 `*` 代表差距同時大於「兩邊 Error 相加」且超過 3%；沒有 `*` 的差距請當作雜訊。
- group B 另有兩欄「vs baseline」：同一個 runtime 內，與舊寫法（該表第一個 baseline 方法）的比值。
- 這台機器的雜訊不小：同一個 benchmark 兩次執行常差 5% 到 10%，因此 0.85 到 1.15 之間的 `*` 請持保留態度。

## Group A + B 結果（第一次完整執行）


#### AllocBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| NonEscaping_Class | 3.50 us (±247.70 ns, sd 285.25 ns) | 23.44 KB | 3.10 us (±48.08 ns, sd 53.44 ns) | 23.44 KB | 0.89 * |
| NonEscaping_Record | 8.07 us (±572.05 ns, sd 612.08 ns) | 39.06 KB | 7.17 us (±156.84 ns, sd 180.62 ns) | 39.06 KB | 0.89 * |
| Closure_Capture | 1.25 us (±68.11 ns, sd 72.88 ns) | 96 B | 1.32 us (±7.78 ns, sd 7.99 ns) | 88 B | 1.06 |
| Delegate_Invoke | 437.49 ns (±6.88 ns, sd 7.37 ns) | 0 B | 435.28 ns (±6.32 ns, sd 7.03 ns) | 0 B | 0.99 |
| NullableBoxing | 11.08 ns (±0.25 ns, sd 0.29 ns) | 24 B | 5.12 ns (±0.11 ns, sd 0.13 ns) | 24 B | 0.46 * |
| GenericEqualityComparer | 1.25 us (±16.72 ns, sd 17.17 ns) | 0 B | 1.05 us (±7.24 ns, sd 7.43 ns) | 0 B | 0.83 * |
| Lambda_Where_Closure | 355.83 ns (±3.40 ns, sd 3.78 ns) | 136 B | 454.85 ns (±7.28 ns, sd 7.48 ns) | 128 B | 1.28 * |
| Tuple_Return | 4.90 ns (±0.04 ns, sd 0.05 ns) | 0 B | 4.66 ns (±0.03 ns, sd 0.03 ns) | 0 B | 0.95 * |

#### AmountConversionBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| Cast_Then_Round | 62.17 us (±292.63 ns, sd 313.11 ns) | 0 B | 120.46 us (±2.70 us, sd 3.10 us) | 0 B | 1.94 * | 1.00 | 1.00 |
| ConvertToDecimal_Then_Round | 60.20 us (±485.22 ns, sd 498.29 ns) | 0 B | 119.10 us (±1.31 us, sd 1.50 us) | 0 B | 1.98 * | 0.97 | 0.99 |
| Parse_Invariant_String | 635.06 us (±9.67 us, sd 10.35 us) | 194.40 KB | 592.23 us (±4.32 us, sd 4.97 us) | 194.40 KB | 0.93 * | 10.22 | 4.92 |
| Decimal_To_Double_Back | 5.03 us (±36.26 ns, sd 35.61 ns) | 0 B | 33.36 us (±312.96 ns, sd 347.86 ns) | 0 B | 6.63 * | 0.08 | 0.28 |

#### AsyncChain

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Chain3_Completed | 61.79 ns (±1.39 ns, sd 1.60 ns) | 80 B | 62.26 ns (±0.96 ns, sd 1.06 ns) | 80 B | 1.01 |
| Chain3_Yielding | 858.47 ns (±28.47 ns, sd 32.78 ns) | 414 B | 686.77 ns (±43.84 ns, sd 46.90 ns) | 414 B | 0.80 * |
| Chain3_Exception | 4.83 us (±85.60 ns, sd 98.57 ns) | 1.70 KB | 3.60 us (±36.98 ns, sd 39.57 ns) | 1.70 KB | 0.75 * |
| Loop100_Completed | 6.12 us (±101.50 ns, sd 116.89 ns) | 7.89 KB | 6.59 us (±99.25 ns, sd 114.29 ns) | 7.89 KB | 1.08 * |

#### CollectionBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Dictionary_StringLookup | 5.88 us (±36.76 ns, sd 40.86 ns) | 0 B | 5.56 us (±45.54 ns, sd 48.73 ns) | 0 B | 0.95 * |
| Dictionary_IgnoreCase_Lookup | 10.98 us (±104.83 ns, sd 120.72 ns) | 0 B | 10.87 us (±52.79 ns, sd 58.68 ns) | 0 B | 0.99 |
| Frozen_StringLookup | 5.08 us (±47.27 ns, sd 54.43 ns) | 0 B | 5.03 us (±42.23 ns, sd 45.19 ns) | 0 B | 0.99 |
| Dictionary_LongLookup | 5.46 us (±35.28 ns, sd 36.23 ns) | 0 B | 5.17 us (±70.22 ns, sd 80.87 ns) | 0 B | 0.95 * |
| ToFrozenDictionary | 42.28 us (±783.89 ns, sd 871.29 ns) | 88.48 KB | 42.82 us (±719.11 ns, sd 769.44 ns) | 88.48 KB | 1.01 |
| Dictionary_BuildAndRemove | 11.48 us (±305.68 ns, sd 327.07 ns) | 99.74 KB | 10.55 us (±511.75 ns, sd 589.34 ns) | 99.74 KB | 0.92 * |
| HashSet_Contains | 14.62 us (±158.23 ns, sd 175.87 ns) | 21.66 KB | 14.16 us (±205.38 ns, sd 236.52 ns) | 21.66 KB | 0.97 * |

#### CollectionExprBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| List_Spread_Default [N=8] | 16.53 ns (±0.56 ns, sd 0.65 ns) | 120 B | 15.55 ns (±0.69 ns, sd 0.79 ns) | 120 B | 0.94 | 1.00 | 1.00 |
| List_NewCapacity_AddRange [N=8] | 18.64 ns (±0.55 ns, sd 0.63 ns) | 184 B | 18.76 ns (±0.66 ns, sd 0.71 ns) | 184 B | 1.01 | 1.13 | 1.21 |
| List_ToList [N=8] | 16.07 ns (±0.30 ns, sd 0.34 ns) | 120 B | 15.77 ns (±0.81 ns, sd 0.90 ns) | 120 B | 0.98 | 0.97 | 1.01 |
| HashSet_Ctor_Comparer [N=8] | 137.73 ns (±2.60 ns, sd 2.89 ns) | 760 B | 133.48 ns (±4.50 ns, sd 5.18 ns) | 760 B | 0.97 | 8.33 | 8.58 |
| List_With_Capacity [N=8] | - | - | 17.97 ns (±0.81 ns, sd 0.93 ns) | 184 B | - | - | 1.16 |
| HashSet_With_Comparer [N=8] | - | - | 131.18 ns (±2.65 ns, sd 3.05 ns) | 760 B | - | - | 8.44 |
| List_Spread_Default [N=1000] | 459.16 ns (±50.40 ns, sd 58.04 ns) | 7.87 KB | 464.03 ns (±25.76 ns, sd 27.56 ns) | 7.87 KB | 1.01 | 1.00 | 1.00 |
| List_NewCapacity_AddRange [N=1000] | 665.93 ns (±35.51 ns, sd 39.47 ns) | 15.68 KB | 634.43 ns (±65.17 ns, sd 75.05 ns) | 15.68 KB | 0.95 | 1.45 | 1.37 |
| List_ToList [N=1000] | 502.89 ns (±29.72 ns, sd 34.22 ns) | 7.87 KB | 465.03 ns (±29.81 ns, sd 34.33 ns) | 7.87 KB | 0.92 | 1.10 | 1.00 |
| HashSet_Ctor_Comparer [N=1000] | 14.31 us (±469.01 ns, sd 540.11 ns) | 71.44 KB | 14.94 us (±611.76 ns, sd 704.50 ns) | 71.44 KB | 1.04 | 31.16 | 32.19 |
| List_With_Capacity [N=1000] | - | - | 616.43 ns (±50.97 ns, sd 58.69 ns) | 15.68 KB | - | - | 1.33 |
| HashSet_With_Comparer [N=1000] | - | - | 14.69 us (±297.43 ns, sd 342.52 ns) | 71.44 KB | - | - | 31.65 |

#### DecimalBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Total_Round2 | 192.63 us (±1.82 us, sd 2.03 us) | 0 B | 193.21 us (±1.78 us, sd 1.90 us) | 0 B | 1.00 |
| Total_Round8 | 589.23 us (±3.66 us, sd 4.21 us) | 0 B | 574.99 us (±5.20 us, sd 5.57 us) | 0 B | 0.98 |
| Add_Sub_Compare | 48.21 us (±476.33 ns, sd 489.16 ns) | 0 B | 48.51 us (±799.08 ns, sd 920.23 ns) | 0 B | 1.01 |
| FromDouble | 126.52 us (±3.47 us, sd 4.00 us) | 0 B | 457.34 us (±3.30 us, sd 3.67 us) | 0 B | 3.61 * |
| ToDouble | 9.99 us (±105.52 ns, sd 117.28 ns) | 0 B | 24.40 us (±170.54 ns, sd 189.55 ns) | 0 B | 2.44 * |
| Parse | 33.30 us (±266.86 ns, sd 296.61 ns) | 0 B | 31.64 us (±272.12 ns, sd 313.38 ns) | 0 B | 0.95 * |
| ToString_Decimal | 61.24 us (±482.19 ns, sd 555.29 ns) | 38.96 KB | 46.22 us (±1.35 us, sd 1.50 us) | 38.96 KB | 0.75 * |
| Round_Double | 9.66 us (±64.20 ns, sd 73.93 ns) | 0 B | 61.54 us (±580.71 ns, sd 570.34 ns) | 0 B | 6.37 * |

#### GuidTimeBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Guid_NewGuid | 568.26 ns (±7.38 ns, sd 7.90 ns) | 0 B | 385.25 ns (±3.85 ns, sd 4.11 ns) | 0 B | 0.68 * |
| Guid_ToString_N | 7.47 ns (±0.17 ns, sd 0.19 ns) | 88 B | 7.38 ns (±0.41 ns, sd 0.45 ns) | 88 B | 0.99 |
| Guid_ToString_D | 8.22 ns (±0.23 ns, sd 0.25 ns) | 96 B | 7.81 ns (±0.30 ns, sd 0.34 ns) | 96 B | 0.95 |
| Guid_Parse | 15.79 ns (±0.15 ns, sd 0.16 ns) | 0 B | 12.72 ns (±0.22 ns, sd 0.24 ns) | 0 B | 0.81 * |
| DateTime_Now | 32.93 ns (±0.28 ns, sd 0.28 ns) | 0 B | 21.33 ns (±0.25 ns, sd 0.28 ns) | 0 B | 0.65 * |
| DateTime_UtcNow | 18.84 ns (±0.17 ns, sd 0.19 ns) | 0 B | 19.79 ns (±0.24 ns, sd 0.28 ns) | 0 B | 1.05 * |
| DateTimeOffset_Now | 36.96 ns (±0.39 ns, sd 0.42 ns) | 0 B | 32.09 ns (±0.24 ns, sd 0.24 ns) | 0 B | 0.87 * |
| DateTime_Custom | 49.54 ns (±0.68 ns, sd 0.70 ns) | 64 B | 52.55 ns (±0.94 ns, sd 1.00 ns) | 64 B | 1.06 * |
| DateTime_G_Invariant | 51.99 ns (±0.59 ns, sd 0.61 ns) | 64 B | 13.98 ns (±0.35 ns, sd 0.40 ns) | 64 B | 0.27 * |
| DateTimeOffset_O | 23.47 ns (±0.50 ns, sd 0.53 ns) | 88 B | 22.87 ns (±1.16 ns, sd 1.33 ns) | 88 B | 0.97 |
| DateTimeOffset_ParseIso | 138.47 ns (±1.87 ns, sd 2.08 ns) | 0 B | 127.50 ns (±2.53 ns, sd 2.91 ns) | 0 B | 0.92 * |
| TimeZone_ConvertFromUtc | 23.25 ns (±0.22 ns, sd 0.25 ns) | 0 B | 11.22 ns (±0.12 ns, sd 0.13 ns) | 0 B | 0.48 * |
| TimeZone_Taipei | 22.82 ns (±0.13 ns, sd 0.14 ns) | 0 B | 11.13 ns (±0.27 ns, sd 0.31 ns) | 0 B | 0.49 * |

#### JoinBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| LeftJoin_Manual_GroupJoin [N=100] | 6.82 us (±225.61 ns, sd 259.81 ns) | 15.77 KB | 6.53 us (±306.84 ns, sd 353.36 ns) | 16.04 KB | 0.96 | 1.00 | 1.00 |
| LeftJoin_Enumerable_Selector [N=100] | 3.41 us (±86.19 ns, sd 99.26 ns) | 5.59 KB | 3.19 us (±100.65 ns, sd 111.87 ns) | 5.87 KB | 0.94 * | 0.50 | 0.49 |
| FullJoin_Manual_UnionKeys [N=100] | 5.30 us (±192.92 ns, sd 214.43 ns) | 7.24 KB | 5.64 us (±194.11 ns, sd 223.54 ns) | 7.24 KB | 1.06 | 0.78 | 0.86 |
| LeftJoin_Enumerable_Tuple [N=100] | - | - | 3.24 us (±71.12 ns, sd 81.91 ns) | 5.85 KB | - | - | 0.50 |
| FullJoin_Enumerable [N=100] | - | - | 14.33 us (±353.38 ns, sd 406.96 ns) | 16.70 KB | - | - | 2.19 |
| LeftJoin_Manual_GroupJoin [N=5000] | 603.37 us (±13.59 us, sd 15.65 us) | 787.22 KB | 500.98 us (±11.79 us, sd 13.57 us) | 783.32 KB | 0.83 * | 1.00 | 1.00 |
| LeftJoin_Enumerable_Selector [N=5000] | 271.75 us (±5.19 us, sd 5.77 us) | 279.23 KB | 235.30 us (±4.71 us, sd 5.04 us) | 275.34 KB | 0.87 * | 0.45 | 0.47 |
| FullJoin_Manual_UnionKeys [N=5000] | 478.06 us (±17.59 us, sd 20.25 us) | 315.13 KB | 505.52 us (±10.07 us, sd 11.60 us) | 315.12 KB | 1.06 | 0.79 | 1.01 |
| LeftJoin_Enumerable_Tuple [N=5000] | - | - | 240.66 us (±16.81 us, sd 19.36 us) | 275.32 KB | - | - | 0.48 |
| FullJoin_Enumerable [N=5000] | - | - | 875.41 us (±22.08 us, sd 25.43 us) | 784.78 KB | - | - | 1.75 |

#### JsonBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Serialize_Reflection | 203.85 us (±8.70 us, sd 10.02 us) | 118.92 KB | 195.17 us (±8.47 us, sd 9.75 us) | 118.92 KB | 0.96 |
| Serialize_SourceGen | 206.16 us (±6.00 us, sd 6.91 us) | 179.55 KB | 202.07 us (±7.85 us, sd 9.04 us) | 179.55 KB | 0.98 |
| SerializeToUtf8_SourceGen | 119.37 us (±2.62 us, sd 3.02 us) | 120.23 KB | 103.83 us (±1.57 us, sd 1.74 us) | 120.23 KB | 0.87 * |
| Deserialize_Reflection | 222.54 us (±2.55 us, sd 2.83 us) | 115.99 KB | 191.30 us (±2.56 us, sd 2.84 us) | 115.99 KB | 0.86 * |
| Deserialize_SourceGen | 191.11 us (±2.52 us, sd 2.90 us) | 115.99 KB | 189.80 us (±5.93 us, sd 6.83 us) | 115.99 KB | 0.99 |

#### LinqBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| GroupBy_Sum | 622.49 us (±20.82 us, sd 23.15 us) | 336.97 KB | 585.68 us (±21.22 us, sd 24.44 us) | 342.35 KB | 0.94 |
| Where_Select_OrderBy_Take | 64.26 us (±3.02 us, sd 3.48 us) | 93.88 KB | 53.59 us (±3.50 us, sd 4.03 us) | 93.88 KB | 0.83 * |
| Sum_Decimal | 99.01 us (±1.80 us, sd 1.93 us) | 40 B | 56.96 us (±1.03 us, sd 1.06 us) | 0 B | 0.58 * |
| ToDictionary_ById | 125.48 us (±4.76 us, sd 5.48 us) | 276.54 KB | 128.85 us (±4.74 us, sd 5.27 us) | 276.52 KB | 1.03 |
| Any_Count_Array | 13.26 us (±484.43 ns, sd 497.48 ns) | 0 B | 12.19 us (±476.85 ns, sd 549.14 ns) | 0 B | 0.92 * |
| Min_Max_Int | 525.99 ns (±8.74 ns, sd 10.07 ns) | 0 B | 565.11 ns (±6.89 ns, sd 6.77 ns) | 0 B | 1.07 * |
| Skip_LastOrDefault | 8.94 ns (±0.35 ns, sd 0.41 ns) | 48 B | 8.07 ns (±0.18 ns, sd 0.21 ns) | 48 B | 0.90 * |
| Foreach_IEnumerableField | 2.24 us (±28.27 ns, sd 31.42 ns) | 0 B | 2.09 us (±71.89 ns, sd 82.79 ns) | 0 B | 0.93 * |

#### NewApiBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| FirstNonWhitespace_Loop | 121.27 ns (±1.90 ns, sd 2.12 ns) | 0 B | 113.03 ns (±3.39 ns, sd 3.91 ns) | 0 B | 0.93 * | 1.00 | 1.00 |
| FirstNonWhitespace_IndexOfAnyExcept | 5.55 ns (±0.07 ns, sd 0.07 ns) | 0 B | 5.56 ns (±0.13 ns, sd 0.15 ns) | 0 B | 1.00 | 0.05 | 0.05 |
| Base64_Convert | 44.86 ns (±1.48 ns, sd 1.70 ns) | 712 B | 40.00 ns (±2.62 ns, sd 3.02 ns) | 712 B | 0.89 * | 0.37 | 0.35 |
| Base64_Convert_Substring | 94.98 ns (±5.13 ns, sd 5.91 ns) | 1.39 KB | 94.47 ns (±5.75 ns, sd 5.91 ns) | 1.39 KB | 0.99 | 0.78 | 0.84 |
| Utf8JsonWriter_New_PerCall | 263.13 ns (±8.03 ns, sd 9.25 ns) | 1.02 KB | 240.72 ns (±3.01 ns, sd 3.09 ns) | 1.02 KB | 0.91 * | 2.17 | 2.13 |
| Utf8JsonWriter_Reset_Reused | - | - | 165.50 ns (±4.25 ns, sd 4.89 ns) | 0 B | - | - | 1.46 |

#### RegexBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Name_Interpreted | 10.63 us (±332.81 ns, sd 369.92 ns) | 0 B | 9.53 us (±51.70 ns, sd 57.47 ns) | 0 B | 0.90 * |
| Name_Compiled | 4.86 us (±128.01 ns, sd 147.41 ns) | 0 B | 4.44 us (±61.06 ns, sd 70.32 ns) | 0 B | 0.91 * |
| Name_Generated | 3.55 us (±75.84 ns, sd 84.30 ns) | 0 B | 3.31 us (±49.72 ns, sd 51.06 ns) | 0 B | 0.93 * |
| Ref_Compiled | 3.48 us (±93.54 ns, sd 107.73 ns) | 0 B | 3.32 us (±154.47 ns, sd 177.89 ns) | 0 B | 0.95 |
| Ref_Generated | 2.83 us (±44.52 ns, sd 51.27 ns) | 0 B | 2.95 us (±106.35 ns, sd 113.79 ns) | 0 B | 1.04 |
| Url_Search_Interpreted | 220.79 ns (±4.49 ns, sd 5.17 ns) | 0 B | 426.51 ns (±21.06 ns, sd 23.40 ns) | 0 B | 1.93 * |
| Url_Search_Compiled | 214.09 ns (±5.02 ns, sd 5.78 ns) | 0 B | 214.63 ns (±8.78 ns, sd 10.11 ns) | 0 B | 1.00 |
| Url_Search_Generated | 229.77 ns (±2.28 ns, sd 2.24 ns) | 0 B | 233.63 ns (±10.67 ns, sd 12.29 ns) | 0 B | 1.02 |

#### SortBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| Span_Sort_Lambda [N=64] | 1.18 us (±229.81 ns, sd 264.65 ns) | 0 B | 1.43 us (±236.49 ns, sd 272.34 ns) | 0 B | 1.21 | 1.00 | 1.00 |
| Array_Sort_ClassComparer [N=64] | 3.85 us (±815.18 ns, sd 938.76 ns) | 88 B | 2.49 us (±482.39 ns, sd 555.52 ns) | 80 B | 0.65 * | 3.26 | 1.75 |
| Span_Sort_ClassComparer [N=64] | 2.96 us (±784.18 ns, sd 871.61 ns) | 88 B | 2.67 us (±536.30 ns, sd 617.60 ns) | 80 B | 0.90 | 2.51 | 1.87 |
| Span_Sort_StructComparer [N=64] | 3.42 us (±607.74 ns, sd 699.88 ns) | 88 B | 1.34 us (±219.65 ns, sd 235.02 ns) | 0 B | 0.39 * | 2.89 | 0.94 |
| Decimal_Array_Sort_ClassComparer [N=64] | 4.18 us (±1.04 us, sd 1.15 us) | 88 B | 2.96 us (±485.99 ns, sd 499.08 ns) | 80 B | 0.71 | 3.54 | 2.08 |
| Decimal_Span_Sort_StructComparer [N=64] | 5.02 us (±1.03 us, sd 1.19 us) | 88 B | 2.97 us (±654.85 ns, sd 754.13 ns) | 0 B | 0.59 * | 4.25 | 2.08 |
| Decimal_LinqOrderByDescending [N=64] | 1.92 us (±514.19 ns, sd 592.14 ns) | 128 B | 1.83 us (±514.97 ns, sd 593.04 ns) | 128 B | 0.95 | 1.63 | 1.28 |
| Span_Sort_Lambda [N=2048] | 60.48 us (±8.66 us, sd 9.97 us) | 0 B | 53.32 us (±5.51 us, sd 5.66 us) | 0 B | 0.88 | 1.00 | 1.00 |
| Array_Sort_ClassComparer [N=2048] | 54.67 us (±10.18 us, sd 11.31 us) | 88 B | 64.00 us (±7.05 us, sd 8.12 us) | 80 B | 1.17 | 0.90 | 1.20 |
| Span_Sort_ClassComparer [N=2048] | 61.90 us (±12.68 us, sd 14.10 us) | 88 B | 53.26 us (±2.58 us, sd 2.54 us) | 80 B | 0.86 | 1.02 | 1.00 |
| Span_Sort_StructComparer [N=2048] | 89.12 us (±17.53 us, sd 20.19 us) | 88 B | 46.94 us (±3.24 us, sd 3.18 us) | 0 B | 0.53 * | 1.47 | 0.88 |
| Decimal_Array_Sort_ClassComparer [N=2048] | 107.21 us (±3.58 us, sd 3.68 us) | 88 B | 108.88 us (±10.41 us, sd 11.98 us) | 80 B | 1.02 | 1.77 | 2.04 |
| Decimal_Span_Sort_StructComparer [N=2048] | 185.32 us (±21.10 us, sd 23.45 us) | 88 B | 104.24 us (±8.99 us, sd 10.35 us) | 0 B | 0.56 * | 3.06 | 1.96 |
| Decimal_LinqOrderByDescending [N=2048] | 8.09 us (±680.02 ns, sd 698.33 ns) | 128 B | 8.68 us (±1.11 us, sd 1.28 us) | 128 B | 1.07 | 0.13 | 0.16 |

#### SpanBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Array_For | 901.01 ns (±44.43 ns, sd 51.17 ns) | 0 B | 869.36 ns (±28.72 ns, sd 33.08 ns) | 0 B | 0.96 |
| Span_For | 887.32 ns (±25.36 ns, sd 29.20 ns) | 0 B | 876.42 ns (±52.43 ns, sd 60.38 ns) | 0 B | 0.99 |
| Array_Foreach | 861.77 ns (±27.23 ns, sd 30.27 ns) | 0 B | 851.77 ns (±8.32 ns, sd 8.54 ns) | 0 B | 0.99 |
| Adjacent_Pairs | 1.65 us (±55.99 ns, sd 64.48 ns) | 0 B | 1.74 us (±20.81 ns, sd 20.44 ns) | 0 B | 1.05 * |
| Reverse_Index | 884.82 ns (±21.39 ns, sd 24.63 ns) | 0 B | 860.52 ns (±32.14 ns, sd 37.01 ns) | 0 B | 0.97 |
| FixedIndex_Reads | 2.04 ns (±0.08 ns, sd 0.10 ns) | 0 B | 1.67 ns (±0.05 ns, sd 0.06 ns) | 0 B | 0.82 * |
| Slice_Window | 982.12 ns (±39.89 ns, sd 45.94 ns) | 0 B | 936.13 ns (±7.42 ns, sd 7.29 ns) | 0 B | 0.95 |
| Span_IndexOf | 315.34 ns (±12.45 ns, sd 14.33 ns) | 0 B | 311.96 ns (±10.20 ns, sd 11.74 ns) | 0 B | 0.99 |
| Span_SequenceEqual | 1.40 ns (±0.06 ns, sd 0.07 ns) | 0 B | 1.40 ns (±0.06 ns, sd 0.07 ns) | 0 B | 1.00 |
| Checked_Sum | 864.19 ns (±31.29 ns, sd 36.04 ns) | 0 B | 893.51 ns (±29.57 ns, sd 34.06 ns) | 0 B | 1.03 |
| Array_Copy_Sort | 2.82 us (±152.97 ns, sd 176.15 ns) | 2.02 KB | 3.07 us (±105.80 ns, sd 121.84 ns) | 2.02 KB | 1.09 |

#### StringBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Split_Csv | 442.16 ns (±18.06 ns, sd 20.80 ns) | 1.90 KB | 369.61 ns (±17.68 ns, sd 20.36 ns) | 1.90 KB | 0.84 * |
| Split_Csv_TrimEntries | 516.06 ns (±23.59 ns, sd 27.16 ns) | 1.90 KB | 444.27 ns (±10.75 ns, sd 11.95 ns) | 1.90 KB | 0.86 * |
| Join | 156.48 ns (±7.96 ns, sd 9.16 ns) | 640 B | 145.78 ns (±3.29 ns, sd 3.53 ns) | 640 B | 0.93 |
| Concat_StringArray | 144.52 ns (±5.61 ns, sd 6.46 ns) | 568 B | 136.81 ns (±5.33 ns, sd 6.14 ns) | 568 B | 0.95 |
| Interpolation | 88.47 ns (±2.56 ns, sd 2.85 ns) | 88 B | 77.17 ns (±3.03 ns, sd 3.49 ns) | 88 B | 0.87 * |
| ToUpperInvariant | 27.29 ns (±1.59 ns, sd 1.83 ns) | 280 B | 27.80 ns (±1.36 ns, sd 1.51 ns) | 280 B | 1.02 |
| ToLowerInvariant | 28.07 ns (±0.81 ns, sd 0.90 ns) | 248 B | 26.61 ns (±0.96 ns, sd 1.10 ns) | 248 B | 0.95 |
| Contains_Ordinal | 5.69 ns (±0.10 ns, sd 0.10 ns) | 0 B | 5.94 ns (±0.23 ns, sd 0.26 ns) | 0 B | 1.04 |
| Contains_IgnoreCase | 12.74 ns (±0.10 ns, sd 0.11 ns) | 0 B | 8.45 ns (±0.21 ns, sd 0.24 ns) | 0 B | 0.66 * |
| IndexOf_Char | 3.38 ns (±0.03 ns, sd 0.03 ns) | 0 B | 3.24 ns (±0.11 ns, sd 0.12 ns) | 0 B | 0.96 * |
| IndexOfAny | 5.04 ns (±0.10 ns, sd 0.11 ns) | 0 B | 4.79 ns (±0.27 ns, sd 0.31 ns) | 0 B | 0.95 |
| Equals_IgnoreCase | 35.52 ns (±1.26 ns, sd 1.45 ns) | 280 B | 34.47 ns (±1.79 ns, sd 1.99 ns) | 280 B | 0.97 |
| StringBuilder_Build | 2.09 us (±88.17 ns, sd 101.54 ns) | 3.65 KB | 1.67 us (±31.54 ns, sd 33.75 ns) | 3.65 KB | 0.80 * |
| Split_Lines_Count | 666.91 ns (±22.15 ns, sd 24.61 ns) | 5.03 KB | 566.77 ns (±16.24 ns, sd 18.71 ns) | 5.03 KB | 0.85 * |
| LineSplit_Enumerate | 166.14 ns (±5.95 ns, sd 6.85 ns) | 0 B | 163.46 ns (±1.13 ns, sd 1.21 ns) | 0 B | 0.98 |

#### TimeoutBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| WhenAny_Delay_AlreadyCompleted | 409.42 ns (±43.11 ns, sd 44.27 ns) | 240 B | 386.74 ns (±54.15 ns, sd 55.61 ns) | 240 B | 0.94 | 1.00 | 1.00 |
| WaitAsync_AlreadyCompleted | 8.10 ns (±0.21 ns, sd 0.24 ns) | 0 B | 8.43 ns (±0.22 ns, sd 0.24 ns) | 0 B | 1.04 | 0.02 | 0.02 |
| WhenAny_Delay_CompletesLater | 1.23 us (±114.46 ns, sd 127.22 ns) | 504 B | 1.33 us (±109.52 ns, sd 121.73 ns) | 500 B | 1.09 | 2.99 | 3.45 |
| WaitAsync_CompletesLater | 613.54 ns (±10.71 ns, sd 10.99 ns) | 399 B | 591.57 ns (±25.72 ns, sd 29.62 ns) | 398 B | 0.96 | 1.50 | 1.53 |
| WhenAny_Delay_WithToken_CompletesLater | 741.40 ns (±27.28 ns, sd 30.32 ns) | 800 B | 654.45 ns (±15.26 ns, sd 17.58 ns) | 798 B | 0.88 * | 1.81 | 1.69 |
| WaitAsync_WithToken_CompletesLater | 764.69 ns (±17.24 ns, sd 19.16 ns) | 599 B | 625.88 ns (±25.34 ns, sd 29.19 ns) | 599 B | 0.82 * | 1.87 | 1.62 |

`*` = |difference| larger than the sum of both 99.9% error margins and more than 3%.

## Group C：Runtime async（net11.0，是否開啟 `runtime-async=on`）

同一份 `AsyncChain.cs`，由 `Bench`（預設，編譯器產生狀態機）與 `RtAsync`（加上 `<Features>runtime-async=on</Features>`）各編一次，皆在 net11.0 上執行。兩個專案在同一個 session、相隔約 30 分鐘內跑完。

**確認設定真的生效**：`GlobalSetup` 以反射讀 `MethodImplAttributes`，輸出如下（取自實際執行紀錄）：

```
[async-check] Controller: MethodImplAttributes=0x0    runtimeAsyncBit(0x2000)=False hasAsyncStateMachineAttribute=True  (runtime=11.0.1)   <- Bench（預設）
[async-check] Controller: MethodImplAttributes=0x2000 runtimeAsyncBit(0x2000)=True  hasAsyncStateMachineAttribute=False (runtime=11.0.1)   <- RtAsync
```

Service、Repository 兩層結果相同。

| Benchmark | net11 預設 Mean / Alloc | net11 runtime-async Mean / Alloc | 比值 |
|---|---|---|---|
| Chain3_Completed（三層全部同步完成） | 62.26 ns / 80 B | 33.64 ns (±0.73) / 0 B | 0.54 |
| Chain3_Yielding（最內層 `Task.Yield`） | 686.77 ns / 414 B | 376.18 ns (±7.92) / 272 B | 0.55 |
| Chain3_Exception（最內層丟例外，最外層 catch） | 3.60 us / 1.70 KB | 1.40 us (±0.01) / 464 B | 0.39 |
| Loop100_Completed（迴圈呼叫 100 次） | 6.59 us / 7.89 KB | 3.52 us (±0.03) / 0 B | 0.53 |

另外，net10 與 net11 在「沒開 runtime-async」時，同步完成的鏈沒有差別（61.79 ns 對 62.26 ns），所以官方文件說的 BCL 已用 runtime-async 編譯，並沒有讓使用者端的同步 await 鏈變快；要得到這個好處必須自己的組件也開啟。

## 重跑（超過 20% 的重點項目）

下表是只針對 `DecimalBench`、`AmountConversionBench`、`RegexBench`、`GuidTimeBench`、`SortBench`、`Sum_Decimal` 再跑一次的結果（第二次執行）。第一次與第二次的方向與量級一致：


#### AmountConversionBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| Cast_Then_Round | 60.90 us (±345.03 ns, sd 397.34 ns) | 0 B | 124.12 us (±4.43 us, sd 5.10 us) | 0 B | 2.04 * | 1.00 | 1.00 |
| ConvertToDecimal_Then_Round | 62.01 us (±482.02 ns, sd 515.75 ns) | 0 B | 134.61 us (±4.92 us, sd 5.67 us) | 0 B | 2.17 * | 1.02 | 1.08 |
| Parse_Invariant_String | 616.09 us (±5.24 us, sd 5.83 us) | 194.40 KB | 628.11 us (±10.51 us, sd 11.68 us) | 194.40 KB | 1.02 | 10.12 | 5.06 |
| Decimal_To_Double_Back | 5.38 us (±105.48 ns, sd 117.24 ns) | 0 B | 34.00 us (±257.89 ns, sd 286.64 ns) | 0 B | 6.32 * | 0.09 | 0.27 |

#### DecimalBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Total_Round2 | 201.41 us (±1.95 us, sd 2.16 us) | 0 B | 199.69 us (±906.50 ns, sd 890.31 ns) | 0 B | 0.99 |
| Total_Round8 | 602.88 us (±3.07 us, sd 3.02 us) | 0 B | 590.61 us (±4.12 us, sd 4.58 us) | 0 B | 0.98 |
| Add_Sub_Compare | 48.55 us (±337.14 ns, sd 388.25 ns) | 0 B | 51.17 us (±1.40 us, sd 1.56 us) | 0 B | 1.05 * |
| FromDouble | 124.18 us (±3.08 us, sd 3.54 us) | 0 B | 516.00 us (±9.01 us, sd 10.37 us) | 0 B | 4.16 * |
| ToDouble | 10.47 us (±64.56 ns, sd 66.30 ns) | 0 B | 25.34 us (±137.25 ns, sd 140.95 ns) | 0 B | 2.42 * |
| Parse | 34.91 us (±275.10 ns, sd 316.80 ns) | 0 B | 33.12 us (±276.85 ns, sd 307.71 ns) | 0 B | 0.95 * |
| ToString_Decimal | 58.92 us (±770.02 ns, sd 886.76 ns) | 38.96 KB | 45.48 us (±345.12 ns, sd 369.28 ns) | 38.96 KB | 0.77 * |
| Round_Double | 10.30 us (±79.44 ns, sd 81.57 ns) | 0 B | 64.22 us (±1.25 us, sd 1.34 us) | 0 B | 6.23 * |

#### GuidTimeBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Guid_NewGuid | 589.00 ns (±2.76 ns, sd 2.95 ns) | 0 B | 411.59 ns (±2.86 ns, sd 3.06 ns) | 0 B | 0.70 * |
| Guid_ToString_N | 7.90 ns (±0.27 ns, sd 0.31 ns) | 88 B | 7.65 ns (±0.26 ns, sd 0.30 ns) | 88 B | 0.97 |
| Guid_ToString_D | 8.67 ns (±0.32 ns, sd 0.36 ns) | 96 B | 8.78 ns (±0.46 ns, sd 0.53 ns) | 96 B | 1.01 |
| Guid_Parse | 16.27 ns (±0.32 ns, sd 0.36 ns) | 0 B | 13.17 ns (±0.13 ns, sd 0.15 ns) | 0 B | 0.81 * |
| DateTime_Now | 35.11 ns (±0.23 ns, sd 0.25 ns) | 0 B | 22.61 ns (±0.11 ns, sd 0.13 ns) | 0 B | 0.64 * |
| DateTime_UtcNow | 19.53 ns (±0.08 ns, sd 0.08 ns) | 0 B | 20.34 ns (±0.31 ns, sd 0.34 ns) | 0 B | 1.04 * |
| DateTimeOffset_Now | 36.47 ns (±0.17 ns, sd 0.19 ns) | 0 B | 34.87 ns (±0.17 ns, sd 0.18 ns) | 0 B | 0.96 * |
| DateTime_Custom | 50.99 ns (±0.35 ns, sd 0.38 ns) | 64 B | 54.32 ns (±0.59 ns, sd 0.68 ns) | 64 B | 1.07 * |
| DateTime_G_Invariant | 52.92 ns (±0.49 ns, sd 0.53 ns) | 64 B | 14.33 ns (±0.34 ns, sd 0.39 ns) | 64 B | 0.27 * |
| DateTimeOffset_O | 24.05 ns (±0.48 ns, sd 0.54 ns) | 88 B | 23.93 ns (±0.45 ns, sd 0.52 ns) | 88 B | 1.00 |
| DateTimeOffset_ParseIso | 147.96 ns (±8.02 ns, sd 9.23 ns) | 0 B | 131.10 ns (±0.63 ns, sd 0.67 ns) | 0 B | 0.89 * |
| TimeZone_ConvertFromUtc | 23.84 ns (±0.15 ns, sd 0.15 ns) | 0 B | 11.81 ns (±0.17 ns, sd 0.18 ns) | 0 B | 0.50 * |
| TimeZone_Taipei | 22.01 ns (±0.26 ns, sd 0.28 ns) | 0 B | 11.23 ns (±0.12 ns, sd 0.13 ns) | 0 B | 0.51 * |

#### LinqBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Sum_Decimal | 104.61 us (±2.22 us, sd 2.47 us) | 40 B | 55.10 us (±655.04 ns, sd 700.89 ns) | 0 B | 0.53 * |

#### RegexBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 |
|---|---|---|---|---|---|
| Url_Search_Interpreted | 218.58 ns (±1.16 ns, sd 1.34 ns) | 0 B | 408.06 ns (±3.60 ns, sd 3.69 ns) | 0 B | 1.87 * |
| Url_Search_Compiled | 226.35 ns (±1.85 ns, sd 1.98 ns) | 0 B | 224.91 ns (±9.49 ns, sd 10.55 ns) | 0 B | 0.99 |
| Url_Search_Generated | 233.95 ns (±1.76 ns, sd 1.81 ns) | 0 B | 223.43 ns (±1.46 ns, sd 1.56 ns) | 0 B | 0.96 * |

#### SortBench

| Benchmark | net10 Mean (Error, StdDev) | net10 Alloc | net11 Mean (Error, StdDev) | net11 Alloc | net11/net10 | vs baseline (net10) | vs baseline (net11) |
|---|---|---|---|---|---|---|---|
| Span_Sort_Lambda [N=64] | 1.83 us (±461.27 ns, sd 531.20 ns) | 0 B | 1.67 us (±344.76 ns, sd 397.03 ns) | 0 B | 0.91 | 1.00 | 1.00 |
| Array_Sort_ClassComparer [N=64] | 3.58 us (±927.34 ns, sd 1.07 us) | 88 B | 5.72 us (±1.38 us, sd 1.59 us) | 80 B | 1.59 | 1.96 | 3.42 |
| Span_Sort_ClassComparer [N=64] | 3.61 us (±864.88 ns, sd 996.00 ns) | 88 B | 3.24 us (±722.67 ns, sd 832.22 ns) | 80 B | 0.90 | 1.97 | 1.94 |
| Span_Sort_StructComparer [N=64] | 4.45 us (±753.22 ns, sd 867.41 ns) | 88 B | 1.29 us (±244.12 ns, sd 271.34 ns) | 0 B | 0.29 * | 2.43 | 0.77 |
| Decimal_Array_Sort_ClassComparer [N=64] | 4.73 us (±870.74 ns, sd 931.68 ns) | 88 B | 3.99 us (±976.16 ns, sd 1.12 us) | 80 B | 0.84 | 2.58 | 2.39 |
| Decimal_Span_Sort_StructComparer [N=64] | 6.83 us (±1.50 us, sd 1.73 us) | 88 B | 1.75 us (±294.30 ns, sd 302.23 ns) | 0 B | 0.26 * | 3.73 | 1.05 |
| Decimal_LinqOrderByDescending [N=64] | 2.35 us (±548.67 ns, sd 631.85 ns) | 128 B | 1.67 us (±451.62 ns, sd 501.97 ns) | 128 B | 0.71 | 1.29 | 1.00 |
| Span_Sort_Lambda [N=2048] | 61.08 us (±10.54 us, sd 12.14 us) | 0 B | 55.36 us (±4.79 us, sd 4.92 us) | 0 B | 0.91 | 1.00 | 1.00 |
| Array_Sort_ClassComparer [N=2048] | 58.80 us (±8.82 us, sd 9.80 us) | 88 B | 69.97 us (±9.23 us, sd 10.63 us) | 80 B | 1.19 | 0.96 | 1.26 |
| Span_Sort_ClassComparer [N=2048] | 53.15 us (±10.74 us, sd 11.93 us) | 88 B | 61.80 us (±8.58 us, sd 9.88 us) | 80 B | 1.16 | 0.87 | 1.12 |
| Span_Sort_StructComparer [N=2048] | 84.14 us (±18.07 us, sd 20.81 us) | 88 B | 56.43 us (±5.78 us, sd 6.42 us) | 0 B | 0.67 * | 1.38 | 1.02 |
| Decimal_Array_Sort_ClassComparer [N=2048] | 127.24 us (±15.94 us, sd 18.36 us) | 88 B | 107.78 us (±7.05 us, sd 7.24 us) | 80 B | 0.85 | 2.08 | 1.95 |
| Decimal_Span_Sort_StructComparer [N=2048] | 190.49 us (±27.11 us, sd 31.22 us) | 88 B | 96.57 us (±5.97 us, sd 5.86 us) | 0 B | 0.51 * | 3.12 | 1.74 |
| Decimal_LinqOrderByDescending [N=2048] | 7.46 us (±732.68 ns, sd 783.96 ns) | 128 B | 9.40 us (±1.49 us, sd 1.72 us) | 128 B | 1.26 | 0.12 | 0.17 |

`*` = |difference| larger than the sum of both 99.9% error margins and more than 3%.

對照（第一次 / 第二次的 net11/net10 比值）：

| Benchmark | 第一次 | 第二次 |
|---|---|---|
| `Math.Round(double, 2)`（Round_Double） | 6.37 | 6.23 |
| `(decimal)double`（FromDouble） | 3.61 | 4.16 |
| `(double)decimal`（ToDouble） | 2.44 | 2.42 |
| decimal 轉 double 再加總（Decimal_To_Double_Back） | 6.63 | 6.32 |
| double 轉 decimal 再四捨五入（Cast_Then_Round） | 1.94 | 2.04 |
| Regex 直譯器搜尋 URL（Url_Search_Interpreted） | 1.93 | 1.87 |
| `DateTime.ToString("G", Invariant)` | 0.27 | 0.27 |
| `TimeZoneInfo.ConvertTimeFromUtc` | 0.48 | 0.50 |
| `DateTime.Now` | 0.65 | 0.64 |
| `Guid.NewGuid()` | 0.68 | 0.70 |
| `Sum(decimal)`（LINQ） | 0.58 | 0.53 |
| 小陣列 `Span.Sort(struct comparer)`，N=64 | 0.39 | 0.29 |
| 大陣列 `Span.Sort(struct comparer)`，N=2048 | 0.53 | 0.67 |

排序的 class comparer 與 lambda 版本（表中沒有 `*` 的幾列）兩次結果互相矛盾（例如 `Array_Sort_ClassComparer [N=64]` 一次 0.65、一次 1.59），那是量測雜訊；排序用 `IterationSetup` 每次重填資料，小陣列時雜訊特別大。

## Group D：行為對照（`./bench.sh --verify`）

不是計時，只是同一段程式在兩個 runtime 上的輸出。

```text
=== net10.0 ===
runtime: 10.0.16 (.NET 10.0.16)
(decimal)1.23d (variable)            = 1.23
(decimal)0.1 (constant)              = 0.1000000000000000055511151231
(decimal)0.1d (variable)             = 0.1
Convert.ToDecimal(0.07d)             = 0.07
Math.Round(655.925d,2,AwayFromZero)  = 655.93
Math.Round(655.925d,2)  (even)       = 655.92
Math.Round(655.925m,2,AwayFromZero)  = 655.93
Math.Round(2.675d,2,AwayFromZero)    = 2.68
Math.Round(1.005d,2,AwayFromZero)    = 1
Math.Round(0.285d,2,AwayFromZero)    = 0.28
(decimal)(1.1d*3d)                   = 3.3
Math.Round((decimal)(19.99d*3d),2)   = 59.97
decimal.Parse("1.23")                = 1.23
1.23m * 1.07m                        = 1.3161
DateTime.Parse("2026-09-11T24:00")                           = FormatException
DateTime.Parse("2026-09-11 24:00:00")                        = FormatException
DateTime.Parse("2026-09-11T24:00:01")                        = FormatException
DateTimeOffset.Parse("2026-09-11T24:00:00+08:00")            = FormatException
TimeOnly.Parse("24:00")                                      = FormatException
TimeOnly.Parse("23:59")                                      = 23:59:00.0000000
DateTime.ParseExact("2026-09-11 24:00","yyyy-MM-dd HH:mm")   = FormatException
=== net11.0 ===
runtime: 11.0.1 (.NET 11.0.1)
(decimal)1.23d (variable)            = 1.2299999999999999822364316060
(decimal)0.1 (constant)              = 0.1000000000000000055511151231
(decimal)0.1d (variable)             = 0.1000000000000000055511151231
Convert.ToDecimal(0.07d)             = 0.0700000000000000066613381478
Math.Round(655.925d,2,AwayFromZero)  = 655.92
Math.Round(655.925d,2)  (even)       = 655.92
Math.Round(655.925m,2,AwayFromZero)  = 655.93
Math.Round(2.675d,2,AwayFromZero)    = 2.67
Math.Round(1.005d,2,AwayFromZero)    = 1
Math.Round(0.285d,2,AwayFromZero)    = 0.28
(decimal)(1.1d*3d)                   = 3.3000000000000002664535259100
Math.Round((decimal)(19.99d*3d),2)   = 59.97
decimal.Parse("1.23")                = 1.23
1.23m * 1.07m                        = 1.3161
DateTime.Parse("2026-09-11T24:00")                           = 2026-09-12T00:00:00.0000000
DateTime.Parse("2026-09-11 24:00:00")                        = 2026-09-12T00:00:00.0000000
DateTime.Parse("2026-09-11T24:00:01")                        = FormatException
DateTimeOffset.Parse("2026-09-11T24:00:00+08:00")            = 2026-09-12T00:00:00.0000000+08:00
TimeOnly.Parse("24:00")                                      = 00:00:00.0000000
TimeOnly.Parse("23:59")                                      = 23:59:00.0000000
DateTime.ParseExact("2026-09-11 24:00","yyyy-MM-dd HH:mm")   = 2026-09-12T00:00:00.0000000
```

重點：

- `(decimal)double` 在 .NET 11 變成「保留 double 的精確二進位值」：`(decimal)1.23d` 由 `1.23` 變成 `1.2299999999999999822364316060`。
- `Math.Round(double, 2, AwayFromZero)` 的結果會變：`655.925` 由 `655.93` 變 `655.92`，`2.675` 由 `2.68` 變 `2.67`（double 本身就存不出剛好的 .925 與 .675，.NET 11 不再偷偷先修正）。`Math.Round(decimal, ...)` 不受影響。
- `"24:00"` 現在可被 `DateTime.Parse`、`DateTimeOffset.Parse`、`TimeOnly.Parse`、`ParseExact("HH:mm")` 接受並視為隔天 00:00；`24:00:01` 仍然失敗。
- 與 `~/doc/dotnet11-research/07-probe-results.md` 的手動探測一致，唯一差異是 `(decimal)0.1`（常數）：該探測在 net10 SDK 下編譯，編譯器把常數折成 `0.1`；本專案用 SDK 11 編譯，兩個 runtime 都得到 `0.1000000000000000055511151231`。也就是說這一格的差異來自「編譯器版本」，不是 runtime。

## 保留 .NET 10 的數字結果：`Net10Compat`（`Bench/Compat/`）

.NET 11 把 `(decimal)double`、`(decimal)float`、`(double)decimal`、`Math.Round(double, digits[, mode])` 改成正確捨入，結果跟 .NET 10 不同（例：`(decimal)1.23d` 從 `1.23` 變成 `1.2299999999999999822364316060`，`Math.Round(655.925, 2, AwayFromZero)` 從 655.93 變成 655.92）。`Bench/Compat/Net10Compat.cs` 逐行移植 dotnet/runtime `release/10.0` 的 `VarDecFromR8`、`VarDecFromR4`、`VarR8FromDec` 與 `Math.Round(double, int, MidpointRounding)`，在任何 runtime 上都產生 .NET 10 的結果（decimal 連 scale 都相同）。

- 等價檢查：`./bench.sh --verify` 最後一段（`Net10CompatCheck`）。在 net10.0 上「內建≠helper」必須是 0；net11.0 上 helper 的 digest 必須等於 net10.0 上內建的 digest。本機實跑：六組（共 1,900 萬筆）全部符合。
- 編譯期常數例外：`const decimal x = (decimal)0.1;` 由編譯器在 build 時計算，用 SDK 11 編譯就會變，即使 TargetFramework 是 net10.0。helper 管不到，請寫 `0.1m`。
- 成本（`./bench.sh --filter '*LegacyNumeric*'`，每次 5,000 筆）：

| benchmark | net10 | net11 |
|---|---|---|
| `(decimal)d` | 50.47 µs | 170.74 µs |
| `Net10Compat.ToDecimal(d)` | 53.87 µs | 53.53 µs |
| G15 format＋parse | 501.53 µs | 484.48 µs |
| `(double)m` | 4.66 µs | 11.84 µs |
| `Net10Compat.ToDouble(m)` | 13.27 µs | 16.20 µs |
| `Math.Round(d, 2, AwayFromZero)` | 4.95 µs | 29.44 µs |
| `Net10Compat.Round(d, 2, AwayFromZero)` | 5.11 µs | 4.74 µs |

G15 format＋parse（常見的「舊結果」寫法）不只慢，對超過 15 位有效數字的值也不一定等於 .NET 10。

## 解讀

以下是對單次 WSL2 執行的判斷，不是結論。

**確實超過誤差、而且兩次都重現的差異**

1. **double 與 decimal 互轉明顯變慢（net11 較差）**：`Math.Round(double, 2)` 約 6.2 倍、`(decimal)double` 3.6 到 4.2 倍、`(double)decimal` 2.4 倍、「double 轉 decimal 再四捨五入」約 2 倍。這與上面「結果的數值也變了」是同一個改動（精確轉換），代價是速度。凡是在熱路徑把外部 API 的 double 金額轉成 decimal 的程式，升級後要同時看正確性與成本；純 decimal 運算（乘、除、加減、`Math.Round(decimal)`）沒有變化（比值 0.98 到 1.01）。
2. **`DateTime.ToString("G", Invariant)` 快 3.7 倍**（52.0 ns 對 14.0 ns）、**`TimeZoneInfo.ConvertTimeFromUtc` 與 `DateTime.Now` 快約 2 倍與 1.5 倍**、**`Guid.NewGuid()` 快約 30%**、**`Sum(decimal)` 快約 45% 且少配置 40 B**。這些與 Toub 文章中的描述方向一致，免改碼。
3. **`Span<T>.Sort` 搭配 struct comparer**：配置由 88 B 降為 0 B，N=64 時快 2.5 到 3.5 倍；在 .NET 10 上 struct comparer 反而比 lambda 慢（vs baseline 2.89 與 1.47），到 net11 變成與 lambda 相當或略快（0.94 與 0.88）。
4. **runtime-async 大幅降低 await 鏈成本**：同步完成路徑 -46% 且零配置，讓出路徑 -45%，例外路徑 -61%（見 group C）。這是 opt-in、官方仍稱 preview 的功能，生產服務請先在 staging 驗證堆疊形狀與監控。
5. **Regex 直譯器（`new Regex(pattern, IgnoreCase)`，沒有 Compiled）搜尋 `(http|https)://` 慢約 1.9 倍**，是這次最意外的退步；`Compiled` 與 `[GeneratedRegex]` 版本不受影響（比值 0.99 到 1.02）。文章預期的是「前綴搜尋大幅加速」，我的測試文字把目標放在長文字最後，沒有觀察到加速；是否因我的 pattern 與輸入造成，需要更多樣本才能下結論。

**差距存在但小（5% 到 20%），多半不要過度解讀**

多數 string、JSON 反序列化、LINQ、StringBuilder、`Split` 等標了 `*` 的項目落在 0.80 到 0.95，方向全部朝 net11 較快；沒有逐項重跑，且這台機器雜訊本身就有 5% 到 10%，把它們看成「net11 整體略快一點」比看成單項改善合理。JSON 序列化（反射與 source generator）、`Dictionary` 與 `FrozenDictionary` 查詢、Regex 的 `Compiled` 與 `GeneratedRegex`、span 與陣列迴圈、`decimal` 乘除、delegate 呼叫，都沒有可確認的差異。

**預期有、但沒看到的**

- `int?` 轉 object 的暫時 box（`NullableBoxing`）時間快一倍，但配置仍是 24 B：我的寫法經過 `NoInlining` 方法邊界，JIT 無法證明不逃逸。
- 沒逃逸的小物件（`NonEscaping_Class`、`NonEscaping_Record`）配置沒有消失（仍是 23 KB 與 39 KB），只快約 11%。逃逸分析的收益在這種「物件寫進迴圈外變數」的寫法上沒有出現。
- 同步完成的三層 await 鏈（沒開 runtime-async）沒有任何差異。
- `Lambda_Where_Closure` 慢 28%（355 ns 對 455 ns），只跑過一次，未重跑，可能是雜訊，也可能是真的退步。

**group B：改寫候選**（同一個 runtime 內，與舊寫法比較）

| 改寫 | 結果 |
|---|---|
| `Task.WhenAny(task, Task.Delay(t))` 改 `task.WaitAsync(t)` | 任務已完成：409 ns 與 240 B 變 8 ns 與 0 B（約 50 倍）。任務稍後完成：1.23 us 與 504 B 變 614 ns 與 399 B（約 2 倍）。帶 token 且稍後完成：0.55 倍。net10 與 net11 都一樣，`WaitAsync` 自 .NET 6 就有，現在就可以改。 |
| `GroupJoin + SelectMany + DefaultIfEmpty` 改 `Enumerable.LeftJoin`（selector 版，.NET 10 已有） | 時間約 0.45 到 0.5 倍、配置約 1/3（N=5000：787 KB 變 279 KB）。net10 與 net11 皆同。.NET 11 新增的 tuple 版與 selector 版相同速度。 |
| 手寫 full join（key 取 `Union` 後各自 `TryGetValue`）改 `FullJoin`（net11） | `FullJoin` 反而慢 1.75 到 2.2 倍且配置多 2.5 倍。兩者語意並不完全等價（`FullJoin` 會建兩份 lookup 並回傳 tuple），這個結果與文章中 27.6 ms 對 1.70 ms 的數字相反，需要更貼近他們 benchmark 的寫法才能比較；目前不要因為效能理由去改。 |
| lambda 或 class comparer 改 struct comparer 給 `Span.Sort`（net11） | 見上方第 3 點；N=2048 的 decimal 排序，struct comparer 比 class comparer 快約 2 倍。 |
| 集合運算式 `[with(capacity: n), .. src]` 取代 `new List<T>(n)` + `AddRange` | 兩者幾乎相同（184 B 對 184 B、0.616 us 對 0.634 us）。比預設 `[.. src]` 慢，因為多配置一倍容量；只有在後續還要大量加入元素時才划算。`[with(StringComparer.OrdinalIgnoreCase), ..]` 與手動 `new HashSet<T>(comparer)` 逐項相同。語法糖，不是效能功能。 |
| `new Utf8JsonWriter` 每次配置，改為 `Reset(Stream, options)` 重用（net11） | 241 ns 與 1.02 KB 變 166 ns 與 0 B（0.69 倍）。 |
| 手寫掃描迴圈找第一個非空白字元，改 `IndexOfAnyExcept(' ')` | 113 ns 變 5.6 ns（約 20 倍）；這是 .NET 8 就有的 API，兩個 runtime 一樣快。我沒有量 `IndexOfAnyWhiteSpace`（沒確認該 API 的名稱與是否可用）與 Base64 的新 API。 |

## 限制

- 單次 WSL2 執行，沒有固定 CPU 頻率、也沒有關閉其他程式；結果只代表相對關係。
- 所有 benchmark 都是微型基準，不能直接換算成服務層級的延遲。
- 沒有量 ASP.NET Core 與 EF Core 本身，只量底層程式碼模式。
- Group C 的兩個 run 是不同專案、不同 process，雖然同一個 session，仍不是同一個 BenchmarkDotNet 執行內的 A/B。
