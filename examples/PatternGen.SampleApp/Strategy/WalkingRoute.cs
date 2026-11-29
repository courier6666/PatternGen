using System.IO;

namespace PatternGen.SampleApp;

public sealed class WalkingRoute : IRouteStrategy
{
    private readonly RouteNavigator _navigator;
    private readonly TextWriter _output;

    public WalkingRoute(RouteNavigator navigator, TextWriter output)
    {
        _navigator = navigator;
        _output = output;
    }

    public void BuildRoute() => _output.WriteLine($"[walking] {_navigator.From} -> {_navigator.To} through the park");
}
