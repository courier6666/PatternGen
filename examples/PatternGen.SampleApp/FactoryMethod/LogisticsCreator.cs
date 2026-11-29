namespace PatternGen.SampleApp;

public partial class LogisticsCreator
{
    public string PlanDelivery(string cargo) => $"Deliver {cargo} by {CreateTransport()}";
}
