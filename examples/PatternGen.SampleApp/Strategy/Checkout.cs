namespace PatternGen.SampleApp;

public partial class Checkout
{
    public decimal Total(decimal amount) => amount + RunCalculate(amount);
}
