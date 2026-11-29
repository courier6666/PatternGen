using System.IO;

namespace PatternGen.SampleApp;

public class WarehouseDashboard : IParcelObserver
{
    private readonly TextWriter _output;

    public WarehouseDashboard(TextWriter output) => _output = output;

    public void Update(Parcel subject)
    {
        _output.WriteLine($"[warehouse] {subject.TrackingCode}: {subject.Status}");
    }
}
