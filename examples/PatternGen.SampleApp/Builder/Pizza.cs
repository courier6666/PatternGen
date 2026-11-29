using System.Collections.Generic;

namespace PatternGen.SampleApp;

public class Pizza
{
    public string Size { get; internal set; } = "medium";

    public List<string> Toppings { get; } = new();

    public override string ToString()
        => Toppings.Count == 0 ? $"{Size} pizza" : $"{Size} pizza with {string.Join(", ", Toppings)}";
}
