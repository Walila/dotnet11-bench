using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Toolchains.NetCoreApp;

namespace Dotnet11Bench;

// Lets the projects run straight from an IDE. BenchmarkDotNet builds and starts each job
// with a `dotnet` CLI; by default that is whatever is first on PATH, which may lack the
// pinned SDK (global.json) or the .NET 10 runtime. When the repo-local ./.dotnet toolchain
// exists, every job uses it, and results go to <repo>/results no matter the working folder.
public static class RepoToolchain
{
    public static readonly string? Root = FindRoot();

    public static string? DotnetPath =>
        Root is null ? null : Path.Combine(Root, ".dotnet", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet") is var p && File.Exists(p) ? p : null;

    public static string ArtifactsPath(string name) =>
        Path.Combine(Root ?? Directory.GetCurrentDirectory(), "results", name);

    public static Job Use(this Job job, CoreRuntime runtime)
    {
        var cli = DotnetPath;
        if (cli is null) return job.WithRuntime(runtime); // fall back to the dotnet on PATH
        var tfm = $"net{runtime.Version.Major}.{runtime.Version.Minor}";
        var settings = new NetCoreAppSettings { TargetFrameworkMoniker = tfm, CliPath = new FileInfo(cli) };
        return job.WithToolchain(CsProjCoreToolchain.From(runtime, settings)); // the toolchain carries the runtime
    }

    private static string? FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "global.json")) && File.Exists(Path.Combine(dir.FullName, "dotnet11-bench.slnx")))
                return dir.FullName;
        return null;
    }
}
