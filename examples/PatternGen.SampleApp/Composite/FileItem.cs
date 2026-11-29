using System.IO;

namespace PatternGen.SampleApp;

public class FileItem : IFileSystemItem
{
    private readonly string _name;
    private readonly TextWriter _output;

    public FileItem(string name, TextWriter output)
    {
        _name = name;
        _output = output;
    }

    public void PrintTree()
    {
        _output.WriteLine($"- {_name}");
    }
}
