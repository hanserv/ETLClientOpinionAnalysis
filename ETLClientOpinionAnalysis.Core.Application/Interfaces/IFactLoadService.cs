namespace ETLClientOpinionAnalysis.Core.Application.Interfaces
{
    public interface IFactLoadService
    {
        Task RunAsync(CancellationToken cancellationToken = default);
    }
}
