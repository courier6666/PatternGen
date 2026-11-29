using System.IO;

namespace PatternGen.SampleApp;

public sealed class DrivingRoute : IRouteStrategy
{
    private readonly RouteNavigator _navigator;
    private readonly TextWriter _output;

    public DrivingRoute(RouteNavigator navigator, TextWriter output)
    {
        _navigator = navigator;
        _output = output;
    }

    public void BuildRoute() => _output.WriteLine($"[driving] {_navigator.From} -> {_navigator.To} via the highway");
}
