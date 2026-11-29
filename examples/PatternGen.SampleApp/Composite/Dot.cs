using System.IO;

namespace PatternGen.SampleApp;

public sealed class Dot : IGraphic
{
    private readonly int _x;
    private readonly int _y;
    private readonly TextWriter _output;

    public Dot(int x, int y, TextWriter output)
    {
        _x = x;
        _y = y;
        _output = output;
    }

    public void Draw() => _output.WriteLine($"dot at ({_x}, {_y})");
}
