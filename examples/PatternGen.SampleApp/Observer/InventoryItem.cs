namespace PatternGen.SampleApp;

public partial class InventoryItem
{
    public InventoryItem(string sku, int quantity)
    {
        Sku = sku;
        Quantity = quantity;
    }

    public string Sku { get; }

    public int Quantity { get; private set; }

    public void Take(int count)
    {
        Quantity -= count;
        RaiseChanged();
    }
}
