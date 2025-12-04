using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

var summary = BenchmarkRunner.Run<RuntimeBenchmarks>();

[MemoryDiagnoser]
public class RuntimeBenchmarks
{
    // 1) Stackalloc small arrays vs heap arrays
    [Benchmark]
    public int SumHeapArray()
    {
        var arr = Enumerable.Range(0, 30).ToArray();
        int sum = 0;
        for (int i = 0; i < arr.Length; i++) sum += arr[i];
        return sum;
    }

    [Benchmark]
    public int SumStackAlloc()
    {
        // C# stackalloc for Span<T>
        Span<int> arr = stackalloc int[] { 1, 2, 3 };
        int sum = 0;
        for (int i = 0; i < arr.Length; i++) sum += arr[i];
        return sum;
    }

    // 2) foreach via IEnumerable<T> (previously costlier due to virtual enumerator) vs index loop
    private readonly int[] customData = Enumerable.Range(0, 1024).ToArray();

    [Benchmark(Baseline = true)]
    public long ForIndexSum()
    {
        long s = 0;
        for (int i = 0; i < customData.Length; i++) s += customData[i];
        return s;
    }

    [Benchmark]
    public long ForeachIEnumerableSum()
    {
        long s = 0;
        IEnumerable<int> ie = customData; // enumerating via IEnumerable<int>
        foreach (var v in ie) s += v;
        return s;
    }

    // 3) small closure allocation vs no-capture delegate
    [Benchmark]
    public int NoCaptureDelegateCalls()
    {
        Func<int, int> f = x => x + 1; // no capture - should be JIT-optimizable
        int s = 0;
        for (int i = 0; i < 1000; i++) s += f(i);
        return s;
    }

    [Benchmark]
    public int CaptureDelegateCalls()
    {
        int capture = 5;
        Func<int, int> f = x => x + capture; // captures local -> historically heap allocated closure, escape analysis may stack allocate
        int s = 0;
        for (int i = 0; i < 1000; i++) s += f(i);
        return s;
    }
}