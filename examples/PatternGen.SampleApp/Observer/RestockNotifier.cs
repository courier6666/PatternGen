using System.IO;

namespace PatternGen.SampleApp;

public sealed class RestockNotifier : IInventoryObserver
{
    private readonly TextWriter _output;
    private readonly int _reorderLevel;

    public RestockNotifier(TextWriter output, int reorderLevel)
    {
        _output = output;
        _reorderLevel = reorderLevel;
    }

    public void Update(object subject)
    {
        var item = (InventoryItem)subject;
        if (item.Quantity <= _reorderLevel)
            _output.WriteLine($"[restock] {item.Sku} has {item.Quantity} left, reorder");
    }
}
