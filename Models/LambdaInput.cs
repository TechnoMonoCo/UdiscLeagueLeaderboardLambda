namespace UDiscLeagueFetcherLambda.Models
{
    public sealed record LambdaInput
    {
        public string Endpoint { get; set; }
        public string League { get; set; }
        public int? Year { get; set; }
        public string EventUrl { get; set; }
    }
}
