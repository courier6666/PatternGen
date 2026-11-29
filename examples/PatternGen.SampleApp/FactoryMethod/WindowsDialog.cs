namespace PatternGen.SampleApp;

public sealed class WindowsDialog : DialogCreator
{
    public override IButton CreateButton() => new WindowsButton();
}
