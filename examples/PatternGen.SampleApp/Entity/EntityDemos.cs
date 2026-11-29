using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;

namespace PatternGen.SampleApp;

public static class EntityDemos
{
    public static void RunCustomer(TextWriter output)
    {
        var customer = new Customer { Id = Guid.NewGuid(), Name = "Ann", Email = "ann@example.com" };
        output.WriteLine(customer.DisplayName());
        output.WriteLine($"serializable: {typeof(Customer).GetCustomAttribute<SerializableAttribute>() is not null}");
    }

    public static void RunShapes(TextWriter output)
    {
        IShape shape = new Circle { Name = "unit circle", Radius = 1 };
        output.WriteLine(FormattableString.Invariant($"{shape.Name}: {shape.Area():0.000}"));
    }

    public static void RunProductDto(TextWriter output)
    {
        var product = new ProductDto { Sku = "P-1", Name = "Lamp", Price = 19.99m };
        output.WriteLine(FormattableString.Invariant($"{product.Name} costs {product.Price}"));
        output.WriteLine($"description: {typeof(ProductDto).GetCustomAttribute<DescriptionAttribute>()?.Description}");
    }

    public static void RunInvoiceRepository(TextWriter output)
    {
        IInvoiceRepository repository = new InMemoryInvoiceRepository();
        repository.Save(new Invoice { Id = 1, Customer = "Ann", Total = 120m });
        repository.Save(new Invoice { Id = 2, Customer = "Ben", Total = 80m });

        var found = repository.Find(2);
        output.WriteLine(FormattableString.Invariant($"found #{found.Id} for {found.Customer} ({found.Total:0.00})"));
        output.WriteLine(FormattableString.Invariant($"{repository.All().Count} invoices, total {repository.All().Sum(i => i.Total):0.00}"));
    }

    public static void RunStaffMember(TextWriter output)
    {
        StaffMember[] staff =
        {
            new Contractor { Name = "Cid", HourlyRate = 50m, HoursPerMonth = 120 },
            new SalariedEmployee { Name = "Dee", AnnualSalary = 60000m }
        };
        foreach (var member in staff)
            output.WriteLine(member.Describe());
    }
}
