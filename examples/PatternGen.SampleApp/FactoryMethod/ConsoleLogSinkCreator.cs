namespace PatternGen.SampleApp;

public sealed class ConsoleLogSinkCreator : LogSinkCreator
{
    public override ILogSink CreateSink() => new ConsoleLogSink();
}
