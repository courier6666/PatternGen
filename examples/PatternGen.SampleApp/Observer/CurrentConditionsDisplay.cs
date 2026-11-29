using System;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class CurrentConditionsDisplay : IWeatherObserver
{
    private readonly TextWriter _output;

    public CurrentConditionsDisplay(TextWriter output) => _output = output;

    public void Update(object subject)
    {
        var station = (WeatherStation)subject;
        _output.WriteLine(FormattableString.Invariant($"[current] {station.Temperature}C, {station.Humidity}% humidity"));
    }
}
