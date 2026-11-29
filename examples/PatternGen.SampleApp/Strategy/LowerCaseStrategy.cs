namespace PatternGen.SampleApp;

public sealed class LowerCaseStrategy : ICaseStrategy
{
    private readonly TextFormatter _formatter;

    public LowerCaseStrategy(TextFormatter formatter) => _formatter = formatter;

    public void Execute() => _formatter.Text = _formatter.Text.ToLowerInvariant();
}
