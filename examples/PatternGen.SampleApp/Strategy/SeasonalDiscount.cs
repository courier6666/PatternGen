namespace PatternGen.SampleApp;

public sealed class SeasonalDiscount : IDiscountStrategy
{
    private readonly ShoppingCart _cart;
    private readonly decimal _percent;

    public SeasonalDiscount(ShoppingCart cart, decimal percent)
    {
        _cart = cart;
        _percent = percent;
    }

    public void ApplyDiscount() => _cart.Total = _cart.Subtotal * (100m - _percent) / 100m;
}
