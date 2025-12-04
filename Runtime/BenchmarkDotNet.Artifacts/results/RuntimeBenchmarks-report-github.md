```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26100.6899/24H2/2024Update/HudsonValley)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.100
  [Host]     : .NET 10.0.0 (10.0.0, 10.0.25.52411), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.0 (10.0.0, 10.0.25.52411), X64 RyuJIT x86-64-v4


```
| Method                 | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |------------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SumHeapArray           |   0.4429 ns | 0.0057 ns | 0.0053 ns | 0.002 |    0.00 |      - |         - |          NA |
| SumStackAlloc          |   0.4494 ns | 0.0229 ns | 0.0214 ns | 0.002 |    0.00 |      - |         - |          NA |
| ForIndexSum            | 245.7860 ns | 3.7672 ns | 3.5238 ns | 1.000 |    0.02 |      - |         - |          NA |
| ForeachIEnumerableSum  | 236.9929 ns | 2.9282 ns | 2.7390 ns | 0.964 |    0.02 |      - |         - |          NA |
| NoCaptureDelegateCalls | 206.3548 ns | 1.3136 ns | 1.2287 ns | 0.840 |    0.01 |      - |         - |          NA |
| CaptureDelegateCalls   | 213.0452 ns | 2.0650 ns | 1.8306 ns | 0.867 |    0.01 | 0.0029 |      24 B |          NA |
