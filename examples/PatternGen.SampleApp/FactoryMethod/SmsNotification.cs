namespace PatternGen.SampleApp;

public sealed class SmsNotification : INotification
{
    public string Channel => "sms";

    public string Send(string recipient) => $"text sent to {recipient}'s phone";
}
