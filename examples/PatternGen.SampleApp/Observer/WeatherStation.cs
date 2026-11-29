namespace PatternGen.SampleApp;

public partial class WeatherStation
{
    public double Temperature { get; private set; }

    public double Humidity { get; private set; }

    public void SetMeasurements(double temperature, double humidity)
    {
        Temperature = temperature;
        Humidity = humidity;
        OnMeasurementsChanged();
    }
}
