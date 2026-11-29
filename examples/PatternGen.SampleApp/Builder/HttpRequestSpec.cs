using System.Collections.Generic;

namespace PatternGen.SampleApp;

public class HttpRequestSpec
{
    public string Method { get; internal set; } = "GET";

    public string Url { get; internal set; } = string.Empty;

    public Dictionary<string, string> Headers { get; } = new();

    public override string ToString() => $"{Method} {Url} ({Headers.Count} headers)";
}
