namespace PatternGen.SampleApp;

public partial class TextFormatter
{
    public TextFormatter(string text) => Text = text;

    public string Text { get; internal set; }
}
