using System;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class ChatBot : IChatParticipant
{
    private readonly TextWriter _output;

    public ChatBot(TextWriter output) => _output = output;

    public void Update(object subject)
    {
        var room = (ChatRoom)subject;
        if (room.LastMessage.Contains("help", StringComparison.OrdinalIgnoreCase))
            _output.WriteLine($"[bot] {room.LastSender}, type /rules to see the room rules");
    }
}
