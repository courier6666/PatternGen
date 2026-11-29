using System.Collections.Generic;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class LeaderboardScoreboard : IScoreboard
{
    private readonly TextWriter _output;
    private readonly Dictionary<string, int> _best = new();
    private string _leader = string.Empty;

    public LeaderboardScoreboard(TextWriter output) => _output = output;

    public void Update(object subject)
    {
        var score = (GameScore)subject;
        if (!_best.TryGetValue(score.Player, out var best) || score.Points > best)
            _best[score.Player] = score.Points;

        if (_leader.Length == 0 || _best[score.Player] > _best[_leader])
            _leader = score.Player;

        _output.WriteLine($"[leaderboard] leader: {_leader} ({_best[_leader]})");
    }
}
