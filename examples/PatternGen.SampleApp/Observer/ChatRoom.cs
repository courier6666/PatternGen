namespace PatternGen.SampleApp;

public partial class ChatRoom
{
    public string LastSender { get; private set; } = string.Empty;

    public string LastMessage { get; private set; } = string.Empty;

    public void Post(string sender, string message)
    {
        LastSender = sender;
        LastMessage = message;
        Broadcast();
    }
}
