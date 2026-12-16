using BenchmarkDotNet.Attributes;

namespace Dotnet11Bench;

/// <summary>Hand-written timeout (WhenAny + Delay) versus Task.WaitAsync. WaitAsync exists since .NET 6.</summary>
[MemoryDiagnoser]
public class TimeoutBench
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    [Benchmark(Baseline = true)]
    public async Task<int> WhenAny_Delay_AlreadyCompleted()
    {
        var work = Task.FromResult(1);
        var winner = await Task.WhenAny(work, Task.Delay(Timeout));
        if (winner != work) throw new TimeoutException();
        return await work;
    }

    [Benchmark]
    public async Task<int> WaitAsync_AlreadyCompleted() => await Task.FromResult(1).WaitAsync(Timeout);

    [Benchmark]
    public async Task<int> WhenAny_Delay_CompletesLater()
    {
        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var work = tcs.Task;
        var t = Task.WhenAny(work, Task.Delay(Timeout));
        tcs.SetResult(1);
        var winner = await t;
        if (winner != work) throw new TimeoutException();
        return await work;
    }

    [Benchmark]
    public async Task<int> WaitAsync_CompletesLater()
    {
        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var t = tcs.Task.WaitAsync(Timeout);
        tcs.SetResult(1);
        return await t;
    }

    [Benchmark]
    public async Task<int> WhenAny_Delay_WithToken_CompletesLater()
    {
        using var cts = new CancellationTokenSource();
        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var work = tcs.Task;
        var t = Task.WhenAny(work, Task.Delay(Timeout, cts.Token));
        tcs.SetResult(1);
        var winner = await t;
        cts.Cancel(); // the pattern people write to avoid the timer leak
        if (winner != work) throw new TimeoutException();
        return await work;
    }

    [Benchmark]
    public async Task<int> WaitAsync_WithToken_CompletesLater()
    {
        using var cts = new CancellationTokenSource();
        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var t = tcs.Task.WaitAsync(Timeout, cts.Token);
        tcs.SetResult(1);
        return await t;
    }
}
