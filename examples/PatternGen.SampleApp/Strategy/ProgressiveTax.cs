using System;

namespace PatternGen.SampleApp;

public class ProgressiveTax : ITaxStrategy
{
    // 10% on the first 100, 20% on the rest.
    public decimal Calculate(decimal amount)
    {
        return Math.Min(amount, 100m) * 0.10m + Math.Max(amount - 100m, 0m) * 0.20m;
    }
}
