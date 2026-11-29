namespace PatternGen.SampleApp;

public sealed class SeaLogistics : LogisticsCreator
{
    public override ITransport CreateTransport() => new Ship();
}
