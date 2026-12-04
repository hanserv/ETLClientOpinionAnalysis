using ETLClientOpinionAnalysis.Core.Domain.Entities.Dwh.Facts;

namespace ETLClientOpinionAnalysis.Core.Domain.Interfaces
{
    public interface IFactOpinionRepository
    {
        Task<string> LoadAsync(IReadOnlyList<FactOpinion> opinions, CancellationToken cancellationToken = default);
    }
}
