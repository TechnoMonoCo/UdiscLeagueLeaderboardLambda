namespace UDiscLeagueFetcherLambda.Models
{
    public class Player
    {
        public string Name { get; set; }
        public Dictionary<string, EventScore> EventScores { get; set; } = [];

        public void BackfillMissingEvents(List<string> eventNames)
        {
            eventNames.ForEach(eventName =>
            {
                if (EventScores.ContainsKey(eventName))
                {
                    return;
                }

                EventScores.Add(eventName, new EventScore { EventName = eventName, });
            });
        }
    }
}
