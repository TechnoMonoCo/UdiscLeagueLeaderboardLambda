using UDiscLeagueFetcherLambda.Models;

namespace UDiscLeagueFetcherLambda.Services.Interfaces
{
    public interface ILeagueService
    {
        Task<List<string>> GetEvents(string league, int year);
        Task<string> GetLeaderboardCsv(string url);
        Task<string> GetEventName(string url);
        Task<LeagueLeaderboard> GetLeagueLeaderboard(string league, int year);
    }
}
