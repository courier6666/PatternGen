namespace PatternGen.SampleApp;

public partial class GameScore
{
    // The model sets mustHaveSubscribe = false, so observers are registered here,
    // through the _observers field declared in the generated half of this class.
    public GameScore(params IScoreboard[] scoreboards)
    {
        foreach (var scoreboard in scoreboards)
            _observers.Add(scoreboard);
    }

    public string Player { get; private set; } = string.Empty;

    public int Points { get; private set; }

    public void Record(string player, int points)
    {
        Player = player;
        Points = points;
        PublishScore();
    }
}
