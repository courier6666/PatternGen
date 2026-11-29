using System;
using System.IO;

namespace PatternGen.SampleApp;

public static class StrategyDemos
{
    public static void RunRouteNavigator(TextWriter output)
    {
        var navigator = new RouteNavigator("Station", "Museum");
        navigator.SetRoute(new DrivingRoute(navigator, output));
        navigator.RunBuildRoute();
        navigator.SetRoute(new WalkingRoute(navigator, output));
        navigator.RunBuildRoute();
    }

    public static void RunShoppingCart(TextWriter output)
    {
        var cart = new ShoppingCart(subtotal: 80m);
        cart.SetDiscount(new NoDiscount(cart));
        cart.RunApplyDiscount();
        output.WriteLine(FormattableString.Invariant($"no discount: {cart.Total:0.00}"));

        cart.SetDiscount(new SeasonalDiscount(cart, percent: 25m));
        cart.RunApplyDiscount();
        output.WriteLine(FormattableString.Invariant($"seasonal discount: {cart.Total:0.00}"));
    }

    public static void RunImageCompressor(TextWriter output)
    {
        var compressor = new ImageCompressor("logo.bmp");
        compressor.SetCompression(new PngCompression(compressor, output));
        compressor.RunCompress();
        compressor.SetCompression(new JpegCompression(compressor, output, quality: 80));
        compressor.RunCompress();
    }

    public static void RunReportExporter(TextWriter output)
    {
        var rows = new[] { "ann", "ben", "cid" };
        new ReportExporter(new CsvExport(rows, output)).RunExport();
        new ReportExporter(new JsonExport(rows, output)).RunExport();
    }

    public static void RunTextFormatter(TextWriter output)
    {
        // The model omits options, so the generated members use the defaults: SetStrategy / RunExecute.
        var formatter = new TextFormatter("Hello Patterns");
        formatter.SetStrategy(new UpperCaseStrategy(formatter));
        formatter.RunExecute();
        output.WriteLine(formatter.Text);

        formatter.SetStrategy(new LowerCaseStrategy(formatter));
        formatter.RunExecute();
        output.WriteLine(formatter.Text);
    }

    public static void RunTaxCalculator(TextWriter output)
    {
        // strategyReturnType + strategyParameters: RunCalculate(amount) returns the strategy's result.
        var checkout = new Checkout();
        try
        {
            checkout.Total(50m);
        }
        catch (InvalidOperationException ex)
        {
            output.WriteLine($"no strategy: {ex.Message}");
        }

        checkout.SetTax(new FlatTax(0.20m));
        output.WriteLine(FormattableString.Invariant($"flat: {checkout.Total(50m):0.00}"));
        checkout.SetTax(new ProgressiveTax());
        output.WriteLine(FormattableString.Invariant($"progressive: {checkout.Total(150m):0.00}"));
    }
}
