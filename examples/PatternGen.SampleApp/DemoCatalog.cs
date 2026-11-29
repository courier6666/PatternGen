using System.Collections.Generic;

namespace PatternGen.SampleApp;

public static class DemoCatalog
{
    public static IReadOnlyList<Demo> All { get; } = new[]
    {
        new Demo("Observer/01-stock-ticker", ObserverDemos.RunStockTicker),
        new Demo("Observer/02-weather-station", ObserverDemos.RunWeatherStation),
        new Demo("Observer/03-chat-room", ObserverDemos.RunChatRoom),
        new Demo("Observer/04-inventory-item", ObserverDemos.RunInventoryItem),
        new Demo("Observer/05-game-score", ObserverDemos.RunGameScore),
        new Demo("Observer/06-parcel-tracking", ObserverDemos.RunParcelTracking),

        new Demo("FactoryMethod/01-report", FactoryMethodDemos.RunReport),
        new Demo("FactoryMethod/02-log-sink", FactoryMethodDemos.RunLogSink),
        new Demo("FactoryMethod/03-logistics", FactoryMethodDemos.RunLogistics),
        new Demo("FactoryMethod/04-dialog", FactoryMethodDemos.RunDialog),
        new Demo("FactoryMethod/05-payment-processor", FactoryMethodDemos.RunPaymentProcessor),
        new Demo("FactoryMethod/06-notification", FactoryMethodDemos.RunNotification),

        new Demo("Strategy/01-route-navigator", StrategyDemos.RunRouteNavigator),
        new Demo("Strategy/02-shopping-cart", StrategyDemos.RunShoppingCart),
        new Demo("Strategy/03-image-compressor", StrategyDemos.RunImageCompressor),
        new Demo("Strategy/04-report-exporter", StrategyDemos.RunReportExporter),
        new Demo("Strategy/05-text-formatter", StrategyDemos.RunTextFormatter),
        new Demo("Strategy/06-tax-calculator", StrategyDemos.RunTaxCalculator),

        new Demo("Builder/01-pizza", BuilderDemos.RunPizza),
        new Demo("Builder/02-email-message", BuilderDemos.RunEmailMessage),
        new Demo("Builder/03-http-request", BuilderDemos.RunHttpRequest),
        new Demo("Builder/04-computer", BuilderDemos.RunComputer),
        new Demo("Builder/05-sql-query", BuilderDemos.RunSqlQuery),
        new Demo("Builder/06-user-profile", BuilderDemos.RunUserProfile),

        new Demo("Composite/01-graphics", CompositeDemos.RunGraphics),
        new Demo("Composite/02-menu", CompositeDemos.RunMenu),
        new Demo("Composite/03-org-chart", CompositeDemos.RunOrgChart),
        new Demo("Composite/04-bill-of-materials", CompositeDemos.RunBillOfMaterials),
        new Demo("Composite/05-task-list", CompositeDemos.RunTaskList),
        new Demo("Composite/06-file-tree", CompositeDemos.RunFileTree),

        new Demo("Entity/01-customer", EntityDemos.RunCustomer),
        new Demo("Entity/02-shapes", EntityDemos.RunShapes),
        new Demo("Entity/03-product-dto", EntityDemos.RunProductDto),
        new Demo("Entity/04-invoice-repository", EntityDemos.RunInvoiceRepository),
        new Demo("Entity/05-staff-member", EntityDemos.RunStaffMember),
    };
}
