using System.Collections.Generic;
using System.IO;

namespace PatternGen.SampleApp;

public static class FactoryMethodDemos
{
    public static void RunReport(TextWriter output)
    {
        foreach (var creator in new List<ReportCreator> { new SalesReportCreator(), new AuditReportCreator() })
            output.WriteLine(creator.Publish());
    }

    public static void RunLogSink(TextWriter output)
    {
        foreach (var creator in new List<LogSinkCreator> { new ConsoleLogSinkCreator(), new MemoryLogSinkCreator() })
            output.WriteLine(creator.Describe());
    }

    public static void RunLogistics(TextWriter output)
    {
        foreach (var creator in new List<LogisticsCreator> { new RoadLogistics(), new SeaLogistics() })
            output.WriteLine(creator.PlanDelivery("20 pallets"));
    }

    public static void RunDialog(TextWriter output)
    {
        foreach (var creator in new List<DialogCreator> { new WindowsDialog(), new WebDialog() })
            output.WriteLine(creator.RenderDialog("Save changes?"));
    }

    public static void RunPaymentProcessor(TextWriter output)
    {
        foreach (var creator in new List<PaymentProcessorCreator> { new CardProcessorCreator(), new WalletProcessorCreator() })
            output.WriteLine(creator.Pay(49.9m));
    }

    public static void RunNotification(TextWriter output)
    {
        // INotification's members come from the product entity in the model.
        foreach (var creator in new List<NotificationCreator> { new EmailNotificationCreator(), new SmsNotificationCreator() })
            output.WriteLine(creator.Notify("ann"));
    }
}
