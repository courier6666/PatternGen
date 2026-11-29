namespace PatternGen.SampleApp;

public sealed class SalesReportCreator : ReportCreator
{
    public override IReport CreateReport() => new SalesReport();
}
