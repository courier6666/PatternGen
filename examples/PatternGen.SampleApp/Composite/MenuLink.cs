using System.IO;

namespace PatternGen.SampleApp;

public sealed class MenuLink : IMenuItem
{
    private readonly string _title;
    private readonly string _url;
    private readonly TextWriter _output;

    public MenuLink(string title, string url, TextWriter output)
    {
        _title = title;
        _url = url;
        _output = output;
    }

    public void Render() => _output.WriteLine($"- {_title} ({_url})");
}
