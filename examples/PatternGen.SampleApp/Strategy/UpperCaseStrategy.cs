namespace PatternGen.SampleApp;

public sealed class UpperCaseStrategy : ICaseStrategy
{
    private readonly TextFormatter _formatter;

    public UpperCaseStrategy(TextFormatter formatter) => _formatter = formatter;

    public void Execute() => _formatter.Text = _formatter.Text.ToUpperInvariant();
}
