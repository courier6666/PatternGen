namespace PatternGen.SampleApp;

public partial class LogSinkCreator
{
    public string Describe() => $"Log entries go to {CreateSink()}";
}
