using System.IO;

namespace PatternGen.SampleApp;

public sealed class JpegCompression : ICompressionStrategy
{
    private readonly ImageCompressor _compressor;
    private readonly TextWriter _output;
    private readonly int _quality;

    public JpegCompression(ImageCompressor compressor, TextWriter output, int quality)
    {
        _compressor = compressor;
        _output = output;
        _quality = quality;
    }

    public void Compress()
        => _output.WriteLine($"[jpeg] {_compressor.FileName} -> {Path.ChangeExtension(_compressor.FileName, ".jpg")} (quality {_quality})");
}
