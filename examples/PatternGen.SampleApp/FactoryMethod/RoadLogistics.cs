namespace PatternGen.SampleApp;

public sealed class RoadLogistics : LogisticsCreator
{
    public override ITransport CreateTransport() => new Truck();
}
