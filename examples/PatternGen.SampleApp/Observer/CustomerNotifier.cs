using System.IO;

namespace PatternGen.SampleApp;

public class CustomerNotifier : IParcelObserver
{
    private readonly TextWriter _output;

    public CustomerNotifier(TextWriter output) => _output = output;

    public void Update(Parcel subject)
    {
        _output.WriteLine($"[customer] {subject.TrackingCode} is now {subject.Status}");
    }
}
