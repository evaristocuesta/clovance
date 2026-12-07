using System.Data;
using Clovance.ApiService.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace Clovance.ApiService.Infrastructure.Database;

public sealed class PostgresTransactionDescriptionSearch(ClovanceDbContext dbContext) : ITransactionDescriptionSearch
{
    public IQueryable<TransactionId> FindMatchingTransactionIds(string searchText)
    {
        var escapedSearchText = LikePattern.Escape(searchText);
        var pattern = $"%{escapedSearchText}%";

        // PostgreSQL ILIKE uses the functional GIN trigram index while allowing a substring
        // match. f_unaccent folds accents (Café/cafe) and lower() folds case, so the search
        // behaves the same way for both. Escaping LIKE metacharacters keeps the user-provided
        // search text literal.
        return dbContext.Transactions
            .FromSqlInterpolated($@"
                SELECT * FROM transactions
                WHERE lower(public.f_unaccent(description)) ILIKE lower(public.f_unaccent({pattern})) ESCAPE '!'")
            .AsNoTracking()
            .Select(transaction => transaction.Id);
    }

    public async Task<IReadOnlyList<DescriptionSuggestionRow>> FindSuggestionsAsync(
        string searchText,
        TransactionType? type,
        int limit,
        CancellationToken cancellationToken)
    {
        var pattern = $"%{LikePattern.Escape(searchText)}%";
        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();

            // Without an explicit type the endpoint keeps its original scope: income and
            // expense history only. An explicit type can also search transfer or loan
            // payment descriptions, which belong to a paired leg each. Opening balances
            // are always excluded: their description is personal and not reused.
            command.CommandText = """
                WITH matches AS (
                    SELECT
                        description,
                        date,
                        count(*) OVER (PARTITION BY lower(public.f_unaccent(description))) AS usage_count,
                        row_number() OVER (
                            PARTITION BY lower(public.f_unaccent(description))
                            ORDER BY date DESC, id DESC
                        ) AS position
                    FROM transactions
                    WHERE lower(public.f_unaccent(description)) ILIKE lower(public.f_unaccent(@pattern)) ESCAPE '!'
                      AND type <> 'OpeningBalance'
                      AND (
                          (@type IS NULL AND type IN ('Income', 'Expense'))
                          OR type = @type
                      )
                )
                SELECT description, date AS last_used, usage_count
                FROM matches
                WHERE position = 1
                ORDER BY date DESC, description ASC
                LIMIT @limit;
                """;

            command.Parameters.Add(new NpgsqlParameter("pattern", pattern));
            command.Parameters.Add(new NpgsqlParameter("type", NpgsqlDbType.Text)
            {
                Value = type is null ? DBNull.Value : type.Value.ToString()
            });
            command.Parameters.Add(new NpgsqlParameter("limit", limit));

            var rows = new List<DescriptionSuggestionRow>();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new DescriptionSuggestionRow
                {
                    Description = reader.GetString(0),
                    LastUsed = reader.GetFieldValue<DateOnly>(1),
                    UsageCount = (int)reader.GetInt64(2)
                });
            }

            return rows;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }
}
