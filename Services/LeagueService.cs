using ClosedXML.Excel;
using HtmlAgilityPack;
using Microsoft.VisualBasic.FileIO;
using System.Data;
using System.Net;
using System.Text;
using UDiscLeagueFetcherLambda.Helpers;
using UDiscLeagueFetcherLambda.Models;
using UDiscLeagueFetcherLambda.Services.Interfaces;

namespace UDiscLeagueFetcherLambda.Services
{
    public class LeagueService : ILeagueService
    {
        private readonly HttpClient HttpClient;

        public LeagueService(HttpClient httpClient)
        {
            HttpClient = httpClient;
        }

        public async Task<string> GetEventName(string url)
        {
            url = Uri.UnescapeDataString(url);
            HtmlDocument document = new();
            document.LoadHtml(await GetPageHtml($"https://udisc.com{url}"));

            const string headerXpath = "//h1";
            HtmlNode header = document.DocumentNode.SelectSingleNode(headerXpath)!;
            if (header == null)
            {
                throw new Exception("The page HTML on UDisc changed...");
            }

            return header.InnerText;
        }

        public async Task<List<string>> GetEvents(string league, int year)
        {
            string url = GetPastEventUrl(league, year);

            // Get first page of results
            List<string> urls = await GetEventsForPage(url);

            // Check for additional pages
            int page = 2;
            List<string> results;
            do
            {
                string pageUrl = $"{url}&page={page}";
                results = await GetEventsForPage(pageUrl);
                urls.AddRange(results);
                page++;
            } while (results.Count > 0);

            return urls;
        }

        private async Task<List<string>> GetEventsForPage(string url)
        {
            url = Uri.UnescapeDataString(url);
            HtmlDocument document = new();
            document.LoadHtml(await GetPageHtml(url));

            const string anchorXpath = "//a[starts-with(@href, '/events/') and not(@href = '/events/add')]";
            HtmlNodeCollection? anchors = document.DocumentNode.SelectNodes(anchorXpath);

            if (anchors == null)
            {
                return new List<string>();
            }

            return anchors
                .Select(x => x.GetAttributeValue("href", string.Empty))
                .Where(x => !string.IsNullOrEmpty(x))
                .Select(x => x.Split("?").First())
                .ToList();
        }

        public async Task<string> GetLeaderboardCsv(string url)
        {
            url = Uri.UnescapeDataString(url);
            string exportUrl = $"https://udisc.com{url}/export";

            byte[] fileBytes = await HttpClient.GetByteArrayAsync(exportUrl);
            using MemoryStream memoryStream = new(fileBytes);
            using XLWorkbook workbook = new(memoryStream);
            IXLWorksheet worksheet = workbook.Worksheets.Worksheet(1);

            string csvContent = ConvertWorksheetToCsv(worksheet);
            return csvContent;
        }

        public async Task<LeagueLeaderboard> GetLeagueLeaderboard(string league, int year)
        {
            List<string> eventUrls = await GetEvents(league, year);

            // Fire and "forget" until needed.
            List<Task<string>> eventNameTasks = eventUrls.Select(GetEventName).ToList();

            // Fetch the CSV data in parallel
            List<DataTable> dataTables = (await GetCsvsForEvents(eventUrls)).Select(ConvertCsvToDataTable).ToList();

            List<string> eventNames = (await Task.WhenAll(eventNameTasks)).ToList();
            return new()
            {
                LeagueName = league,
                LeagueYear = year,
                EventNames = eventNames,
                Players = DataTablesToPlayers(dataTables, eventNames),
            };
        }

        private static string GetPastEventUrl(string league, int year)
        {
            return $"https://udisc.com/leagues/{league}/schedule?status=past&year={year}&canceledEvents=hide";
        }

        private async Task<string> GetPageHtml(string url, int redirectCount = 0)
        {
            url = Uri.UnescapeDataString(url);
            HttpResponseMessage response = await HttpClient.GetAsync(url);
            if (response.StatusCode == HttpStatusCode.Redirect)
            {
                if (redirectCount > 5)
                {
                    throw new HttpRequestException("Too many redirects - check your URL.");
                }
                return await GetPageHtml(response.Headers!.Location!.ToString(), redirectCount + 1);
            }

            _ = response.EnsureSuccessStatusCode();

            string body = await response.Content.ReadAsStringAsync();
            return body;
        }

        private static string ConvertWorksheetToCsv(IXLWorksheet ws, char delimiter = ',')
        {
            IXLRange? range = ws.RangeUsed();
            if (range == null)
            {
                return string.Empty;
            }

            StringBuilder sb = new();
            int rows = range.RowCount();
            int cols = range.ColumnCount();

            for (int r = 1; r <= rows; r++)
            {
                string[] fields = new string[cols];
                for (int c = 1; c <= cols; c++)
                {
                    IXLCell cell = range.Cell(r, c);
                    string text = cell.GetString();

                    // Escape special CSV characters (quotes, delimiters, newlines)
                    if (text.Contains(delimiter) || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
                    {
                        text = $"\"{text.Replace("\"", "\"\"")}\"";
                    }
                    fields[c - 1] = text;
                }
                _ = sb.AppendLine(string.Join(delimiter, fields));
            }

            return sb.ToString();
        }

        private async Task<List<string>> GetCsvsForEvents(List<string> urls)
        {
            Task<string>[] tasks = urls.Select(GetLeaderboardCsv).ToArray();
            return (await Task.WhenAll(tasks)).ToList();
        }

        private static DataTable ConvertCsvToDataTable(string csv)
        {
            {
                DataTable dt = new();

                using (StringReader stringReader = new(csv))
                using (TextFieldParser parser = new(stringReader))
                {
                    parser.TextFieldType = FieldType.Delimited;
                    parser.SetDelimiters(",");
                    // Prevents issues with dates containing commas
                    parser.HasFieldsEnclosedInQuotes = true;

                    bool isFirstRow = true;

                    while (!parser.EndOfData)
                    {
                        string[] fields = parser.ReadFields();

                        if (isFirstRow)
                        {
                            foreach (string header in fields)
                            {
                                _ = dt.Columns.Add(header);
                            }
                            isFirstRow = false;
                        }
                        else
                        {
                            _ = dt.Rows.Add(fields);
                        }
                    }
                }

                return dt;
            }
        }

        private static Dictionary<string, Player> DataTablesToPlayers(List<DataTable> dataTables, List<string> eventNames)
        {
            Dictionary<string, Player> players = new();
            for (int i = 0; i < dataTables.Count; i++)
            {
                string eventName = eventNames[i];

                DataTable dataTable = dataTables[i];
                foreach (DataRow row in dataTable.Rows)
                {
                    string playerName = row["name"].ToString() ?? string.Empty;
                    bool foundPlayer = players.TryGetValue(playerName, out Player player);
                    player ??= new Player { Name = playerName, };

                    player.EventScores.Add(eventName, row.ToEventScore(dataTable.Rows.Count, eventName));
                    players[playerName] = player;
                }
            }
            players.Values.ToList().ForEach(p => p.BackfillMissingEvents(eventNames));
            return players;
        }
    }
}
