namespace PatternGen.SampleApp;

public sealed class WebDialog : DialogCreator
{
    public override IButton CreateButton() => new HtmlButton();
}
