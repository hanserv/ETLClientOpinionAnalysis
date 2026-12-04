using System.Data;
using ETLClientOpinionAnalysis.Core.Domain.Entities.Dwh.Facts;
using ETLClientOpinionAnalysis.Core.Domain.Interfaces;
using ETLClientOpinionAnalysis.Core.Domain.Settings;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ETLClientOpinionAnalysis.Infrastructure.Repositories
{
    public class FactOpinionRepository : IFactOpinionRepository
    {
        private readonly WarehouseSettings _settings;

        public FactOpinionRepository(IOptions<WarehouseSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task<string> LoadAsync(IReadOnlyList<FactOpinion> opinions, CancellationToken cancellationToken = default)
        {
            if (opinions.Count == 0)
            {
                return "No hay opiniones para cargar.";
            }

            if (string.IsNullOrWhiteSpace(_settings.ConnectionString))
            {
                throw new InvalidOperationException("La cadena de conexion del warehouse no esta configurada.");
            }

            var table = BuildDataTable(opinions);

            await using var connection = new SqlConnection(_settings.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand("fact.usp_LoadOpinion", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.Add(new SqlParameter("@Opinions", SqlDbType.Structured)
            {
                TypeName = "fact.OpinionTableType",
                Value = table
            });

            var result = new SqlParameter("@p_result", SqlDbType.VarChar, -1)
            {
                Direction = ParameterDirection.Output
            };
            command.Parameters.Add(result);

            await command.ExecuteNonQueryAsync(cancellationToken);

            return result.Value as string ?? string.Empty;
        }

        #region Private Methods
        private static DataTable BuildDataTable(IReadOnlyList<FactOpinion> opinions)
        {
            var table = new DataTable();

            table.Columns.Add("Channel", typeof(string));
            table.Columns.Add("Platform", typeof(string));
            table.Columns.Add("SourceRecordId", typeof(int));
            table.Columns.Add("ClientId", typeof(string));
            table.Columns.Add("ProductId", typeof(int));
            table.Columns.Add("OpinionDate", typeof(DateTime));
            table.Columns.Add("SentimentKey", typeof(int));
            table.Columns.Add("CommentText", typeof(string));
            table.Columns.Add("Score", typeof(byte));

            foreach (var item in opinions)
            {
                table.Rows.Add(
                    item.Channel,
                    item.Platform,
                    item.SourceRecordId,
                    (object?)item.ClientId ?? DBNull.Value,
                    item.ProductId,
                    item.OpinionDate.ToDateTime(TimeOnly.MinValue),
                    item.SentimentKey,
                    item.CommentText,
                    (object?)item.Score ?? DBNull.Value);
            }

            return table;
        }
        #endregion
    }
}
