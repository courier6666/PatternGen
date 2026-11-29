namespace PatternGen.SampleApp;

public class EmailMessage
{
    public string To { get; internal set; } = string.Empty;

    public string Subject { get; internal set; } = string.Empty;

    public string Body { get; internal set; } = string.Empty;

    public override string ToString() => $"To: {To} | Subject: {Subject} | {Body}";
}
