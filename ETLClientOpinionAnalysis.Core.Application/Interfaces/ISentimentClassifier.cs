namespace ETLClientOpinionAnalysis.Core.Application.Interfaces
{
    public interface ISentimentClassifier
    {
        int Classify(string comment);
    }
}
