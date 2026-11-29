namespace PatternGen.SampleApp;

public partial class NotificationCreator
{
    public string Notify(string recipient)
    {
        var notification = CreateNotification();
        return $"[{notification.Channel}] {notification.Send(recipient)}";
    }
}
