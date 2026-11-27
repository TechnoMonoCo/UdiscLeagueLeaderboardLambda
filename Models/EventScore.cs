namespace UDiscLeagueFetcherLambda.Models
{
    public class EventScore
    {
        public bool Participated { get; set; } = false;
        public int Points { get; set; }
        public int? Position { get; set; }
        public int? HandicapPosition { get; set; }
        public int? HandicapPoints { get; set; }
        public required string EventName { get; set; }

        public static EventScore CreateNonParticipatedEventScore(string eventName)
        {
            return new EventScore { EventName = eventName };
        }
    }
}
