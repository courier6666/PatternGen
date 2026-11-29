using System.Collections.Generic;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class CsvExport : IExportStrategy
{
    private readonly IReadOnlyList<string> _rows;
    private readonly TextWriter _output;

    public CsvExport(IReadOnlyList<string> rows, TextWriter output)
    {
        _rows = rows;
        _output = output;
    }

    public void Export() => _output.WriteLine(string.Join(",", _rows));
}
