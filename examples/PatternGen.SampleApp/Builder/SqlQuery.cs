using System.Collections.Generic;

namespace PatternGen.SampleApp;

public class SqlQuery
{
    public string Table { get; internal set; } = string.Empty;

    public List<string> Columns { get; } = new();

    public string Where { get; internal set; } = string.Empty;

    public override string ToString()
    {
        var columns = Columns.Count == 0 ? "*" : string.Join(", ", Columns);
        var sql = $"SELECT {columns} FROM {Table}";
        return Where.Length == 0 ? sql : $"{sql} WHERE {Where}";
    }
}
