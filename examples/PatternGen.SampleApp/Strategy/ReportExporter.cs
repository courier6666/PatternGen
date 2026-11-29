namespace PatternGen.SampleApp;

public partial class ReportExporter
{
    // The model sets mustHaveSetter = false, so the strategy is fixed at construction time
    // through the _exporter field declared in the generated half of this class.
    public ReportExporter(IExportStrategy exporter) => _exporter = exporter;
}
