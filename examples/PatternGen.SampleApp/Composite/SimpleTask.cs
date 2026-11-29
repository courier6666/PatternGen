using System.IO;

namespace PatternGen.SampleApp;

public sealed class SimpleTask : ITaskItem
{
    private readonly string _title;
    private readonly TextWriter _output;

    public SimpleTask(string title, TextWriter output)
    {
        _title = title;
        _output = output;
    }

    public bool IsDone { get; private set; }

    public void Operation()
    {
        IsDone = true;
        _output.WriteLine($"[x] {_title}");
    }
}
