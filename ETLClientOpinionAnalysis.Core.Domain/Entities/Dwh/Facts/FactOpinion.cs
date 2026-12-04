namespace ETLClientOpinionAnalysis.Core.Domain.Entities.Dwh.Facts
{
    public class FactOpinion
    {
        public string Channel { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public int SourceRecordId { get; set; }
        public string? ClientId { get; set; }
        public int ProductId { get; set; }
        public DateOnly OpinionDate { get; set; }
        public int SentimentKey { get; set; }
        public string CommentText { get; set; } = string.Empty;
        public byte? Score { get; set; }
    }
}
