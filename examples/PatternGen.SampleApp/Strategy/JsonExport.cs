using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PatternGen.SampleApp;

public sealed class JsonExport : IExportStrategy
{
    private readonly IReadOnlyList<string> _rows;
    private readonly TextWriter _output;

    public JsonExport(IReadOnlyList<string> rows, TextWriter output)
    {
        _rows = rows;
        _output = output;
    }

    public void Export() => _output.WriteLine("[" + string.Join(",", _rows.Select(r => "\"" + r + "\"")) + "]");
}
