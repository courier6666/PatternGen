namespace PatternGen.SampleApp;

public class FlatTax : ITaxStrategy
{
    private readonly decimal _rate;

    public FlatTax(decimal rate) => _rate = rate;

    public decimal Calculate(decimal amount)
    {
        return amount * _rate;
    }
}
