namespace Dotnet11Bench;

/// <summary>
/// Marks a benchmark that uses an API or syntax only available on net11.0. The method still exists on net10.0
/// (as a stub) so the generated BenchmarkDotNet project compiles, and the config filters it out of the net10 job.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class Net11OnlyAttribute : Attribute { }
