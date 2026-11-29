namespace PatternGen.SampleApp;

public sealed class EmailNotification : INotification
{
    public string Channel => "email";

    public string Send(string recipient) => $"mail queued for {recipient}@example.com";
}
