using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

/// <summary>Three-level async chain shaped like controller -> service -> repository.</summary>
[MemoryDiagnoser]
public class AsyncChain
{
    private readonly Dictionary<int, decimal> _prices = new();
    private int _id;

    [GlobalSetup]
    public void Setup()
    {
        for (var i = 0; i < 1024; i++) _prices[i] = i * 1.5m;
        // Evidence for group C: is the method really compiled as runtime-async?
        foreach (var name in new[] { nameof(Controller), nameof(Service), nameof(Repository) })
        {
            var m = typeof(AsyncChain).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
            var flags = m.GetMethodImplementationFlags();
            var hasSm = m.GetCustomAttribute<System.Runtime.CompilerServices.AsyncStateMachineAttribute>() != null;
            var line = $"[async-check] {name}: MethodImplAttributes=0x{(int)flags:X} runtimeAsyncBit(0x2000)={(((int)flags & 0x2000) != 0)} hasAsyncStateMachineAttribute={hasSm} (runtime={Environment.Version})";
            Console.WriteLine(line);
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "async-check.txt"), line + Environment.NewLine);
        }
    }

    private async ValueTask<decimal> Repository(int id)
    {
        // Completed path: dictionary hit.
        if (_prices.TryGetValue(id & 1023, out var v)) return v;
        await Task.Yield();
        return 0m;
    }

    private async ValueTask<decimal> Service(int id)
    {
        var b = await Repository(id);
        return b + 1m;
    }

    private async Task<decimal> Controller(int id)
    {
        var b = await Service(id);
        return b * 1.01m;
    }

    // Uncompleted path: repository really yields once.
    private async ValueTask<decimal> RepositoryYield(int id)
    {
        await Task.Yield();
        return _prices[id & 1023];
    }

    private async ValueTask<decimal> ServiceYield(int id)
    {
        var b = await RepositoryYield(id);
        return b + 1m;
    }

    private async Task<decimal> ControllerYield(int id) => (await ServiceYield(id)) * 1.01m;

    private async Task<decimal> ControllerThrow(int id)
    {
        try { return await ServiceThrow(id); } catch (InvalidOperationException) { return -1m; }
    }
    private async ValueTask<decimal> ServiceThrow(int id) => await RepositoryThrow(id);
    private async ValueTask<decimal> RepositoryThrow(int id)
    {
        if (id >= 0) throw new InvalidOperationException("out of stock");
        await Task.Yield();
        return 0m;
    }

    [Benchmark]
    public Task<decimal> Chain3_Completed() => Controller(_id++);

    [Benchmark]
    public Task<decimal> Chain3_Yielding() => ControllerYield(_id++);

    [Benchmark]
    public Task<decimal> Chain3_Exception() => ControllerThrow(_id++);

    [Benchmark]
    public async Task<decimal> Loop100_Completed()
    {
        decimal sum = 0;
        for (var i = 0; i < 100; i++) sum += await Controller(i);
        return sum;
    }
}
