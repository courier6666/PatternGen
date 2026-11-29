namespace PatternGen.SampleApp;

public partial class RouteNavigator
{
    public RouteNavigator(string from, string to)
    {
        From = from;
        To = to;
    }

    public string From { get; }

    public string To { get; }
}
