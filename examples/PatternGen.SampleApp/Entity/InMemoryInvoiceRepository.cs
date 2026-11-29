using System.Collections.Generic;
using System.Linq;

namespace PatternGen.SampleApp;

public sealed class InMemoryInvoiceRepository : IInvoiceRepository
{
    private readonly Dictionary<int, Invoice> _invoices = new();

    public Invoice Find(int id) => _invoices[id];

    public void Save(Invoice invoice) => _invoices[invoice.Id] = invoice;

    public IReadOnlyList<Invoice> All() => _invoices.Values.OrderBy(i => i.Id).ToList();
}
