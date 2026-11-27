namespace UDiscLeagueFetcherLambda.Models
{
    public class LeagueLeaderboard
    {
        public string LeagueName { get; set; }
        public int LeagueYear { get; set; }
        public Dictionary<string, Player> Players { get; set; } = [];
        public List<string> EventNames { get; set; }
    }
}
