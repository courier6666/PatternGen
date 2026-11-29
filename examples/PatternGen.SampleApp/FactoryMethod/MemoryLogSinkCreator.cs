namespace PatternGen.SampleApp;

public sealed class MemoryLogSinkCreator : LogSinkCreator
{
    public override ILogSink CreateSink() => new MemoryLogSink();
}
