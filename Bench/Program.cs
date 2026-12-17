using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Dotnet11Bench;

if (args.Contains("--verify"))
{
    Verify.Run();
    return;
}

// Same code, two runtimes. Noisy WSL2 box: more iterations than the default.
Job Make(CoreRuntime rt, string id) => Job.Default.WithWarmupCount(5).WithIterationCount(20).WithIterationTime(Perfolizer.Horology.TimeInterval.FromMilliseconds(250)).WithId(id).Use(rt);

var config = ManualConfig.Create(DefaultConfig.Instance)
    .AddJob(Make(CoreRuntime.Core10_0, "net10"), Make(CoreRuntime.Core11_0, "net11"))
    .AddExporter(JsonExporter.Full)
    .HideColumns("TargetFrameworkMoniker")
    .AddFilter(new BenchmarkDotNet.Filters.SimpleFilter(bc =>
        !(bc.Job.Id == "net10" && bc.Descriptor.WorkloadMethod.IsDefined(typeof(Net11OnlyAttribute), false))))
    .WithOptions(ConfigOptions.DisableOptimizationsValidator)
    .WithArtifactsPath(Environment.GetEnvironmentVariable("BENCH_ARTIFACTS") ?? RepoToolchain.ArtifactsPath("main"));

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
