namespace PatternGen.SampleApp;

public partial class DialogCreator
{
    public string RenderDialog(string title) => $"'{title}' dialog with {CreateButton()}";
}
