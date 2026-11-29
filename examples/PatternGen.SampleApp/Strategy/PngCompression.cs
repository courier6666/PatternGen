using System.IO;

namespace PatternGen.SampleApp;

public sealed class PngCompression : ICompressionStrategy
{
    private readonly ImageCompressor _compressor;
    private readonly TextWriter _output;

    public PngCompression(ImageCompressor compressor, TextWriter output)
    {
        _compressor = compressor;
        _output = output;
    }

    public void Compress()
        => _output.WriteLine($"[png] {_compressor.FileName} -> {Path.ChangeExtension(_compressor.FileName, ".png")} (lossless)");
}
