namespace PatternGen.SampleApp;

public sealed class AuditReportCreator : ReportCreator
{
    public override IReport CreateReport() => new AuditReport();
}
