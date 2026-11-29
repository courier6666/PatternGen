using System;
using System.Linq;

namespace PatternGen.SampleApp;

internal static class Program
{
    public static int Main(string[] args)
    {
        var demos = args.Length == 0
            ? DemoCatalog.All
            : DemoCatalog.All.Where(d => args.Any(a => d.Name.StartsWith(a, StringComparison.OrdinalIgnoreCase))).ToList();

        if (demos.Count == 0)
        {
            Console.Error.WriteLine($"No demo matches: {string.Join(", ", args)}");
            return 1;
        }

        foreach (var demo in demos)
        {
            Console.WriteLine($"== {demo.Name} ==");
            demo.Run(Console.Out);
            Console.WriteLine();
        }

        return 0;
    }
}
