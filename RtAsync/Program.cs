using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Dotnet11Bench;

// Runs the shared AsyncChain benchmark compiled with runtime-async=on (net11.0 only).
var config = DefaultConfig.Instance
    .AddJob(Job.Default.WithWarmupCount(5).WithIterationCount(20).WithIterationTime(Perfolizer.Horology.TimeInterval.FromMilliseconds(250)).WithId("net11-runtime-async").Use(BenchmarkDotNet.Environments.CoreRuntime.Core11_0))
    .HideColumns("TargetFrameworkMoniker")
    .WithArtifactsPath(Dotnet11Bench.RepoToolchain.ArtifactsPath("rtasync"));
BenchmarkSwitcher.FromAssembly(typeof(Dotnet11Bench.AsyncChain).Assembly).Run(args, config);
