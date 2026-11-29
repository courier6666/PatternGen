using System.Reflection;

namespace PatternGen.SampleApp.Tests;

/// <summary>
/// Runs the sample app's demos, i.e. executes generated code together with the hand-written code that uses it.
/// Roslyn verification only proves the generated code compiles; these tests prove it also behaves as the pattern intends.
/// </summary>
public class SampleAppDemoTests
{
    private static readonly Dictionary<string, string[]> ExpectedOutput = new()
    {
        ["Observer/01-stock-ticker"] = new[]
        {
            "[display] ACME: 120",
            "[display] ACME: 155.5",
            "[alert] ACME crossed 150 (price 155.5)",
            "[alert] ACME crossed 150 (price 160)",
        },
        ["Observer/02-weather-station"] = new[]
        {
            "[current] 21.5C, 40% humidity",
            "[stats] min 21.5C, max 21.5C",
            "[current] 18C, 55% humidity",
            "[stats] min 18C, max 21.5C",
        },
        ["Observer/03-chat-room"] = new[]
        {
            "[bob] got 'hi bob' from alice",
            "[alice] got 'can someone help me?' from bob",
            "[bot] bob, type /rules to see the room rules",
        },
        ["Observer/04-inventory-item"] = new[] { "[restock] SKU-42 has 2 left, reorder" },
        ["Observer/05-game-score"] = new[]
        {
            "[leaderboard] leader: ann (120)",
            "[leaderboard] leader: ann (120)",
            "[leaderboard] leader: ben (150)",
        },

        ["FactoryMethod/01-report"] = new[] { "Publishing the sales report", "Publishing the audit report" },
        ["FactoryMethod/02-log-sink"] = new[] { "Log entries go to the console", "Log entries go to an in-memory buffer" },
        ["FactoryMethod/03-logistics"] = new[] { "Deliver 20 pallets by truck over road", "Deliver 20 pallets by ship over sea" },
        ["FactoryMethod/04-dialog"] = new[]
        {
            "'Save changes?' dialog with a native Windows button",
            "'Save changes?' dialog with an HTML <button>",
        },
        ["FactoryMethod/05-payment-processor"] = new[] { "Paid 49.90 via card", "Paid 49.90 via digital wallet" },

        ["Strategy/01-route-navigator"] = new[]
        {
            "[driving] Station -> Museum via the highway",
            "[walking] Station -> Museum through the park",
        },
        ["Strategy/02-shopping-cart"] = new[] { "no discount: 80.00", "seasonal discount: 60.00" },
        ["Strategy/03-image-compressor"] = new[]
        {
            "[png] logo.bmp -> logo.png (lossless)",
            "[jpeg] logo.bmp -> logo.jpg (quality 80)",
        },
        ["Strategy/04-report-exporter"] = new[] { "ann,ben,cid", "[\"ann\",\"ben\",\"cid\"]" },
        ["Strategy/05-text-formatter"] = new[] { "HELLO PATTERNS", "hello patterns" },

        ["Builder/01-pizza"] = new[] { "large pizza with mozzarella, basil" },
        ["Builder/02-email-message"] = new[] { "To: team@example.com | Subject: Release 1.0 | Shipped today." },
        ["Builder/03-http-request"] = new[] { "POST https://api.example.com/orders (2 headers)" },
        ["Builder/04-computer"] = new[] { "8-core CPU, 32 GB RAM, 1000 GB SSD" },
        ["Builder/05-sql-query"] = new[] { "SELECT id, name FROM users WHERE active = 1" },

        ["Composite/01-graphics"] = new[] { "dot at (1, 1)", "dot at (2, 2)", "dot at (3, 3)" },
        ["Composite/02-menu"] = new[] { "- Home (/)", "- Docs (/docs)", "- About (/about)" },
        ["Composite/03-org-chart"] = new[]
        {
            "Ann, CEO",
            "Dana, Engineer",
            "Eli, Engineer",
            "company has 2 direct units",
        },
        ["Composite/04-bill-of-materials"] = new[]
        {
            "M4 screw x 8 = 0.80",
            "M6 screw x 4 = 1.00",
            "M8 screw x 2 = 0.80",
            "machine has 2 top-level parts",
        },
        ["Composite/05-task-list"] = new[] { "[x] fix bug #12", "[x] write changelog", "[x] tag version" },

        ["Observer/06-parcel-tracking"] = new[]
        {
            "[customer] PX-1 is now shipped",
            "[warehouse] PX-1: shipped",
            "[warehouse] PX-1: delivered",
        },
        ["FactoryMethod/06-notification"] = new[] { "[email] mail queued for ann@example.com", "[sms] text sent to ann's phone" },
        ["Strategy/06-tax-calculator"] = new[] { "no strategy: No ITaxStrategy has been set.", "flat: 60.00", "progressive: 170.00" },
        ["Builder/06-user-profile"] = new[] { "Ann, 34, ann@example.com", "each Build() returns a new instance" },
        ["Composite/06-file-tree"] = new[] { "- readme.md", "- a.cs", "- b.cs", "3 files" },

        ["Entity/01-customer"] = new[] { "Ann <ann@example.com>", "serializable: True" },
        ["Entity/02-shapes"] = new[] { "unit circle: 3.142" },
        ["Entity/03-product-dto"] = new[] { "Lamp costs 19.99", "description: A product in the catalog" },
        ["Entity/04-invoice-repository"] = new[] { "found #2 for Ben (80.00)", "2 invoices, total 200.00" },
        ["Entity/05-staff-member"] = new[] { "Cid earns 6000.00 per month", "Dee earns 5000.00 per month" },
    };

    public static IEnumerable<object[]> DemoNames() => DemoCatalog.All.Select(d => new object[] { d.Name });

    [Theory]
    [MemberData(nameof(DemoNames))]
    public void Demo_produces_expected_output(string name)
    {
        var demo = DemoCatalog.All.Single(d => d.Name == name);
        Assert.True(ExpectedOutput.TryGetValue(name, out var expected), $"No expected output recorded for '{name}'.");

        using var output = new StringWriter { NewLine = "\n" };
        demo.Run(output);

        var actual = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Every_sample_request_has_a_demo_and_vice_versa()
    {
        var samplesDir = Path.Combine(RepoRoot(), "samples");
        var sampleNames = Directory
            .EnumerateFiles(samplesDir, "*.request.json", SearchOption.AllDirectories)
            .Where(p => Path.GetDirectoryName(p) != samplesDir)
            .Select(p => Path.GetRelativePath(samplesDir, p).Replace('\\', '/').Replace(".request.json", string.Empty))
            .OrderBy(n => n, StringComparer.Ordinal);

        var demoNames = DemoCatalog.All.Select(d => d.Name).OrderBy(n => n, StringComparer.Ordinal);

        Assert.Equal(sampleNames, demoNames);
    }

    [Fact]
    public void HashSet_observer_collection_ignores_duplicate_subscriptions()
    {
        using var output = new StringWriter();
        var station = new WeatherStation();
        var display = new CurrentConditionsDisplay(output);
        station.Subscribe(display);
        station.Subscribe(display);

        station.SetMeasurements(20, 50);

        Assert.Single(output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void Generated_builder_returns_a_new_product_per_build()
    {
        var builder = new PizzaBuilder().WithSize("small");
        var first = builder.Build();
        var second = builder.Build();

        Assert.NotSame(first, second);
        Assert.Equal("small", first.Size);
        Assert.Equal("medium", second.Size);
    }

    [Fact]
    public void Generated_composite_exposes_its_children()
    {
        var folder = new Folder();
        var file = new FileItem("x", TextWriter.Null);
        folder.Add(file);

        Assert.Same(file, Assert.Single(folder.Children));
    }

    [Fact]
    public void Generated_strategy_with_return_type_throws_without_a_strategy()
    {
        Assert.Throws<InvalidOperationException>(() => new Checkout().RunCalculate(1m));
    }

    [Fact]
    public void Builder_returns_the_product_it_configured()
    {
        var computer = new ComputerBuilder().WithCpu("4-core CPU").WithRam(16).WithStorage(512).Assemble();

        Assert.Equal("4-core CPU", computer.Cpu);
        Assert.Equal(16, computer.RamGb);
        Assert.Equal(512, computer.StorageGb);
    }

    [Fact]
    public void Composite_operation_reaches_nested_leaves()
    {
        using var output = new StringWriter();
        var leafA = new SimpleTask("a", output);
        var leafB = new SimpleTask("b", output);
        var inner = new TaskGroup();
        inner.Add(leafB);
        var root = new TaskGroup();
        root.Add(leafA);
        root.Add(inner);

        root.Operation();

        Assert.True(leafA.IsDone);
        Assert.True(leafB.IsDone);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PatternGen.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate PatternGen.sln from test output path.");
    }
}
