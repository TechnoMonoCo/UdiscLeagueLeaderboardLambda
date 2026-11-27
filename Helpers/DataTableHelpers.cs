using System.Data;
using UDiscLeagueFetcherLambda.Models;

namespace UDiscLeagueFetcherLambda.Helpers
{
    public static class DataTableHelpers
    {
        public static EventScore ToEventScore(this DataRow row, int playerCount, string eventName)
        {
            int? position = ParseNullableInt(row["position_raw"].ToString());
            int? handicapPosition = row.HasKey("handicap_position_raw") ? ParseNullableInt(row["handicap_position_raw"].ToString()) : null;
            return new EventScore()
            {
                Participated = true,
                EventName = eventName,
                Position = position,
                Points = position == null ? 0 : playerCount + 1 - position.Value,
                HandicapPosition = handicapPosition,
                HandicapPoints = handicapPosition == null ? 0 : playerCount + 1 - handicapPosition,
            };
        }

        private static bool HasKey(this DataRow row, string key)
        {
            return row.Table.Columns.Contains(key);
        }

        private static int? ParseNullableInt(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return int.TryParse(value, out int parsedValue) ? parsedValue : null;
        }
    }
}
