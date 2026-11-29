using System.IO;

namespace PatternGen.SampleApp;

public sealed class ChatUser : IChatParticipant
{
    private readonly string _name;
    private readonly TextWriter _output;

    public ChatUser(string name, TextWriter output)
    {
        _name = name;
        _output = output;
    }

    public void Update(object subject)
    {
        var room = (ChatRoom)subject;
        if (room.LastSender != _name)
            _output.WriteLine($"[{_name}] got '{room.LastMessage}' from {room.LastSender}");
    }
}
