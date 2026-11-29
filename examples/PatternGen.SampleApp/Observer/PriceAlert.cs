using System;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class PriceAlert : IStockObserver
{
    private readonly TextWriter _output;
    private readonly decimal _threshold;

    public PriceAlert(TextWriter output, decimal threshold)
    {
        _output = output;
        _threshold = threshold;
    }

    public void Update(object subject)
    {
        var ticker = (StockTicker)subject;
        if (ticker.Price >= _threshold)
            _output.WriteLine(FormattableString.Invariant($"[alert] {ticker.Symbol} crossed {_threshold} (price {ticker.Price})"));
    }
}
