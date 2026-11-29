using System;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class StatisticsDisplay : IWeatherObserver
{
    private readonly TextWriter _output;
    private double _min = double.MaxValue;
    private double _max = double.MinValue;

    public StatisticsDisplay(TextWriter output) => _output = output;

    public void Update(object subject)
    {
        var station = (WeatherStation)subject;
        _min = Math.Min(_min, station.Temperature);
        _max = Math.Max(_max, station.Temperature);
        _output.WriteLine(FormattableString.Invariant($"[stats] min {_min}C, max {_max}C"));
    }
}
