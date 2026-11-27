using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.Lambda.RuntimeSupport;
using Amazon.Lambda.Serialization.SystemTextJson;
using System.Text.Json;
using UDiscLeagueFetcherLambda.Models;
using UDiscLeagueFetcherLambda.Services;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]

namespace UDiscLeagueFetcherLambda;

public class Function
{
    private static readonly Dictionary<LambdaInput, APIGatewayProxyResponse> Cache = [];

    private static readonly LeagueService leagueService = new(new HttpClient());

    private static async Task Main()
    {
        Function fn = new();
        Func<APIGatewayProxyRequest, ILambdaContext, APIGatewayProxyResponse> handler = fn.FunctionHandler;
        await LambdaBootstrapBuilder.Create(handler, new DefaultLambdaJsonSerializer())
            .Build()
            .RunAsync();
    }

    public APIGatewayProxyResponse FunctionHandler(APIGatewayProxyRequest request, ILambdaContext _)
    {
        IDictionary<string, string> queryParams = request.QueryStringParameters ?? new Dictionary<string, string>();

        int? year = null;
        if (queryParams.TryGetValue("Year", out string? stringYear))
        {
            if (int.TryParse(stringYear, out int intYear))
            {
                year = intYear;
            }
        }

        LambdaInput input = new()
        {
            Endpoint = queryParams.TryGetValue("Endpoint", out string? endpoint) ? endpoint : null,
            League = queryParams.TryGetValue("League", out string? league) ? league : null,
            Year = year,
            EventUrl = queryParams.TryGetValue("EventUrl", out string? url) ? url : null
        };

        if (Cache.TryGetValue(input, out APIGatewayProxyResponse? value) && value != null)
        {
            return value;
        }

        string output;
        int statusCode = 200;
        switch (input.Endpoint)
        {
            case "GetEvents":
                output = GetEvents(input);
                break;
            case "GetEventCsv":
                output = GetEventCsv(input);
                break;
            case "GetEventName":
                output = GetEventName(input);
                break;
            case "GetLeagueLeaderboard":
                output = GetLeagueLeaderboard(input);
                break;
            default:
                output = "Check your endpoint";
                statusCode = 404;
                break;
        }

        APIGatewayProxyResponse response = new()
        {
            Body = output,
            StatusCode = statusCode,
            Headers = new Dictionary<string, string>
            {
                { "Content-Type", "application/json" },
                { "Access-Control-Allow-Origin", "*" }  // or your specific domain
            },
        };

        Cache.Add(input, response);
        return response;
    }

    private string GetEvents(LambdaInput input)
    {
        if (!input.Year.HasValue || string.IsNullOrEmpty(input.League))
        {
            return "Get Events: Check your input";
        }


        List<string> events = leagueService.GetEvents(input.League, input.Year.Value).Result;
        return JsonSerializer.Serialize(events);
    }

    public string GetEventCsv(LambdaInput input)
    {
        if (string.IsNullOrEmpty(input.EventUrl))
        {
            return "Get Event CSV: Check inputs";
        }

        return leagueService.GetLeaderboardCsv(input.EventUrl).Result;
    }

    public string GetEventName(LambdaInput input)
    {
        if (string.IsNullOrEmpty(input.EventUrl))
        {
            return "Get Event Name: Check inputs";
        }

        return leagueService.GetEventName(input.EventUrl).Result;
    }

    public string GetLeagueLeaderboard(LambdaInput input)
    {
        if (!input.Year.HasValue || string.IsNullOrEmpty(input.League))
        {
            return "Leaderboard: Check inputs";
        }

        LeagueLeaderboard result = leagueService.GetLeagueLeaderboard(input.League, input.Year.Value).Result;
        return JsonSerializer.Serialize(result);
    }
}
