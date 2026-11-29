using System;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class PriceDisplay : IStockObserver
{
    private readonly TextWriter _output;

    public PriceDisplay(TextWriter output) => _output = output;

    public void Update(object subject)
    {
        var ticker = (StockTicker)subject;
        _output.WriteLine(FormattableString.Invariant($"[display] {ticker.Symbol}: {ticker.Price}"));
    }
}
