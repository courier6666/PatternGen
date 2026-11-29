namespace PatternGen.SampleApp;

public sealed class MemoryLogSink : ILogSink
{
    public override string ToString() => "an in-memory buffer";
}
