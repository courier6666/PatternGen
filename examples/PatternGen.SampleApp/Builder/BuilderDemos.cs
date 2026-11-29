using System.IO;

namespace PatternGen.SampleApp;

public static class BuilderDemos
{
    public static void RunPizza(TextWriter output)
    {
        var pizza = new PizzaBuilder()
            .WithSize("large")
            .AddTopping("mozzarella")
            .AddTopping("basil")
            .Build();
        output.WriteLine(pizza);
    }

    public static void RunEmailMessage(TextWriter output)
    {
        var email = new EmailMessageBuilder()
            .SendTo("team@example.com")
            .WithSubject("Release 1.0")
            .WithBody("Shipped today.")
            .Create();
        output.WriteLine(email);
    }

    public static void RunHttpRequest(TextWriter output)
    {
        var request = new HttpRequestSpecBuilder()
            .Post("https://api.example.com/orders")
            .WithHeader("Accept", "application/json")
            .WithHeader("Authorization", "Bearer <token>")
            .ToRequest();
        output.WriteLine(request);
    }

    public static void RunComputer(TextWriter output)
    {
        var computer = new ComputerBuilder()
            .WithCpu("8-core CPU")
            .WithRam(32)
            .WithStorage(1000)
            .Assemble();
        output.WriteLine(computer);
    }

    public static void RunSqlQuery(TextWriter output)
    {
        // The model omits options.buildMethod, so the generated build method uses the default name Build().
        var query = new SqlQueryBuilder()
            .From("users")
            .Select("id", "name")
            .Filter("active = 1")
            .Build();
        output.WriteLine(query);
    }

    public static void RunUserProfile(TextWriter output)
    {
        // UserProfile comes from the Entity pattern; its With… methods from generateWithMethods.
        var builder = new UserProfileBuilder();
        var first = builder.WithName("Ann").WithAge(34).WithEmail("ann@example.com").Build();
        var second = builder.WithName("Ben").Build();

        output.WriteLine(first);
        output.WriteLine(ReferenceEquals(first, second) ? "same instance" : "each Build() returns a new instance");
    }
}
