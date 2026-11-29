using System.Linq;

namespace PatternGen.SampleApp;

public partial class Folder
{
    // Children is generated; counting files recursively is this app's own logic.
    public int CountFiles() => Children.Sum(c => c is Folder folder ? folder.CountFiles() : 1);
}
