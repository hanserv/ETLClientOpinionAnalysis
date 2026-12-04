using System.Globalization;
using ETLClientOpinionAnalysis.Core.Application.Interfaces;
using ETLClientOpinionAnalysis.Core.Domain.Entities.Api;
using ETLClientOpinionAnalysis.Core.Domain.Entities.Csv;
using ETLClientOpinionAnalysis.Core.Domain.Entities.Db;
using ETLClientOpinionAnalysis.Core.Domain.Entities.Dwh.Facts;
using ETLClientOpinionAnalysis.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace ETLClientOpinionAnalysis.Core.Application.Services
{
    public class FactLoadService : IFactLoadService
    {
        private readonly IStagingRepository _staging;
        private readonly IFactOpinionRepository _repository;
        private readonly ISentimentClassifier _classifier;
        private readonly ILogger<FactLoadService> _logger;

        public FactLoadService(IStagingRepository staging, IFactOpinionRepository repository,
            ISentimentClassifier classifier, ILogger<FactLoadService> logger)
        {
            _staging = staging;
            _repository = repository;
            _classifier = classifier;
            _logger = logger;
        }

        public async Task RunAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Inicia la carga de la tabla de hechos");

            var opinions = new List<FactOpinion>();
            opinions.AddRange(await BuildSurveysAsync(cancellationToken));
            opinions.AddRange(await BuildWebReviewsAsync(cancellationToken));
            opinions.AddRange(await BuildSocialCommentsAsync(cancellationToken));

            _logger.LogInformation("Opiniones preparadas: {Count}", opinions.Count);

            var result = await _repository.LoadAsync(opinions, cancellationToken);
            _logger.LogInformation("Opinion: {Result}", result);
        }

        #region Private Methods
        private async Task<List<FactOpinion>> BuildSurveysAsync(CancellationToken cancellationToken)
        {
            var surveys = await _staging.ReadAsync<Survey>("surveys", cancellationToken);
            var opinions = new List<FactOpinion>();
            var skipped = 0;

            foreach (var s in surveys)
            {
                if (string.IsNullOrWhiteSpace(s.Comentario)
                    || !int.TryParse(s.IdOpinion, out var id)
                    || !int.TryParse(s.IdProducto, out var productId)
                    || !byte.TryParse(s.PuntajeSatisfaccion, out var score)
                    || !DateOnly.TryParseExact(s.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                           DateTimeStyles.None, out var date))
                {
                    skipped++;
                    continue;
                }

                opinions.Add(new FactOpinion
                {
                    Channel = "Encuesta",
                    Platform = "N/A",
                    SourceRecordId = id,
                    ClientId = s.IdCliente,
                    ProductId = productId,
                    OpinionDate = date,
                    SentimentKey = _classifier.Classify(s.Comentario),
                    CommentText = s.Comentario,
                    Score = score
                });
            }

            if (skipped > 0)
            {
                _logger.LogWarning("Encuestas descartadas por datos invalidos: {Count}", skipped);
            }

            return opinions;
        }

        private async Task<List<FactOpinion>> BuildWebReviewsAsync(CancellationToken cancellationToken)
        {
            var reviews = await _staging.ReadAsync<WebReview>("web_reviews", cancellationToken);

            return reviews
                .Where(r => !string.IsNullOrWhiteSpace(r.Comment))
                .Select(r => new FactOpinion
                {
                    Channel = "Reseña web",
                    Platform = "N/A",
                    SourceRecordId = r.Id,
                    ClientId = r.ClientId.ToString(),
                    ProductId = r.ProductId,
                    OpinionDate = r.Date,
                    SentimentKey = _classifier.Classify(r.Comment),
                    CommentText = r.Comment,
                    Score = (byte)r.Rating
                })
                .ToList();
        }

        private async Task<List<FactOpinion>> BuildSocialCommentsAsync(CancellationToken cancellationToken)
        {
            var comments = await _staging.ReadAsync<SocialComment>("social_comments", cancellationToken);

            return comments
                .Where(c => !string.IsNullOrWhiteSpace(c.Comment))
                .Select(c => new FactOpinion
                {
                    Channel = "Red social",
                    Platform = c.Source,
                    SourceRecordId = c.Id,
                    ClientId = c.ClientId?.ToString(),
                    ProductId = c.ProductId,
                    OpinionDate = c.Date,
                    SentimentKey = _classifier.Classify(c.Comment),
                    CommentText = c.Comment,
                    Score = null
                })
                .ToList();
        }
        #endregion
    }
}
