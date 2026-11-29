namespace PatternGen.SampleApp;

public sealed class NoDiscount : IDiscountStrategy
{
    private readonly ShoppingCart _cart;

    public NoDiscount(ShoppingCart cart) => _cart = cart;

    public void ApplyDiscount() => _cart.Total = _cart.Subtotal;
}
