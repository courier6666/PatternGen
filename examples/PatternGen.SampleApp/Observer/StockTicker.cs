namespace PatternGen.SampleApp;

public partial class StockTicker
{
    public StockTicker(string symbol) => Symbol = symbol;

    public string Symbol { get; }

    public decimal Price { get; private set; }

    public void UpdatePrice(decimal price)
    {
        Price = price;
        Notify();
    }
}
