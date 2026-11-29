namespace PatternGen.SampleApp;

public partial class PizzaBuilder
{
    public PizzaBuilder WithSize(string size)
    {
        _product.Size = size;
        return this;
    }

    public PizzaBuilder AddTopping(string topping)
    {
        _product.Toppings.Add(topping);
        return this;
    }
}
