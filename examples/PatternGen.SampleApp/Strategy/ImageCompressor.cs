namespace PatternGen.SampleApp;

public partial class ImageCompressor
{
    public ImageCompressor(string fileName) => FileName = fileName;

    public string FileName { get; }
}
