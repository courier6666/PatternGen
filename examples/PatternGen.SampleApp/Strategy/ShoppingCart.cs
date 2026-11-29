namespace PatternGen.SampleApp;

public partial class ShoppingCart
{
    public ShoppingCart(decimal subtotal)
    {
        Subtotal = subtotal;
        Total = subtotal;
    }

    public decimal Subtotal { get; }

    public decimal Total { get; internal set; }
}
