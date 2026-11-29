using System.IO;

namespace PatternGen.SampleApp;

public static class ObserverDemos
{
    public static void RunStockTicker(TextWriter output)
    {
        var ticker = new StockTicker("ACME");
        var display = new PriceDisplay(output);
        ticker.Subscribe(display);
        ticker.Subscribe(new PriceAlert(output, threshold: 150m));

        ticker.UpdatePrice(120m);
        ticker.UpdatePrice(155.5m);
        ticker.Unsubscribe(display);
        ticker.UpdatePrice(160m);
    }

    public static void RunWeatherStation(TextWriter output)
    {
        var station = new WeatherStation();
        var current = new CurrentConditionsDisplay(output);
        station.Subscribe(current);
        station.Subscribe(current); // HashSet: the duplicate subscription is ignored
        station.Subscribe(new StatisticsDisplay(output));

        station.SetMeasurements(21.5, 40);
        station.SetMeasurements(18, 55);
    }

    public static void RunChatRoom(TextWriter output)
    {
        var room = new ChatRoom();
        room.Subscribe(new ChatUser("alice", output));
        room.Subscribe(new ChatUser("bob", output));
        room.Subscribe(new ChatBot(output));

        room.Post("alice", "hi bob");
        room.Post("bob", "can someone help me?");
    }

    public static void RunInventoryItem(TextWriter output)
    {
        var item = new InventoryItem("SKU-42", quantity: 10);
        var notifier = new RestockNotifier(output, reorderLevel: 3);
        item.Subscribe(notifier);

        item.Take(4);
        item.Take(4);
        item.Unsubscribe(notifier);
        item.Take(1);
    }

    public static void RunGameScore(TextWriter output)
    {
        var score = new GameScore(new LeaderboardScoreboard(output));

        score.Record("ann", 120);
        score.Record("ben", 90);
        score.Record("ben", 150);
    }

    public static void RunParcelTracking(TextWriter output)
    {
        // typedUpdate: observers receive a Parcel, not an object, so no cast is needed.
        var parcel = new Parcel("PX-1");
        var customer = new CustomerNotifier(output);
        parcel.Subscribe(customer);
        parcel.Subscribe(new WarehouseDashboard(output));

        parcel.UpdateStatus("shipped");
        parcel.Unsubscribe(customer);
        parcel.UpdateStatus("delivered");
    }
}
