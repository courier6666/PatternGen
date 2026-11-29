namespace PatternGen.SampleApp;

public partial class Parcel
{
    public Parcel(string trackingCode) => TrackingCode = trackingCode;

    public string TrackingCode { get; }

    public string Status { get; private set; } = "created";

    public void UpdateStatus(string status)
    {
        Status = status;
        StatusChanged();
    }
}
