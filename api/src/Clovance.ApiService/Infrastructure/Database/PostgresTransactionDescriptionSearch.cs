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
        bool includeAllTypes,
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

            // Without an explicit type or includeAllTypes the endpoint keeps its original
            // scope: income and expense history only. An explicit type can also search
            // transfer or loan payment descriptions, which belong to a paired leg each.
            // includeAllTypes lifts the type restriction entirely for the list filter.
            // Opening balances are excluded otherwise: their description is personal and
            // not reused by the transaction forms.
            command.CommandText = """
                WITH matches AS (
                    SELECT
                        description,
                        date,
                        category_id,
                        count(*) OVER (PARTITION BY lower(public.f_unaccent(description))) AS usage_count,
                        row_number() OVER (
                            PARTITION BY lower(public.f_unaccent(description))
                            ORDER BY date DESC, id DESC
                        ) AS position,
                        first_value(category_id) OVER (
                            PARTITION BY lower(public.f_unaccent(description))
                            ORDER BY (category_id IS NULL) ASC, date DESC, id DESC
                        ) AS latest_category_id
                    FROM transactions
                    WHERE lower(public.f_unaccent(description)) ILIKE lower(public.f_unaccent(@pattern)) ESCAPE '!'
                      AND (
                          @include_all_types = true
                          OR (
                              type <> 'OpeningBalance'
                              AND (
                                  (@type IS NULL AND type IN ('Income', 'Expense'))
                                  OR type = @type
                              )
                          )
                      )
                )
                SELECT
                    matches.description,
                    matches.date AS last_used,
                    matches.usage_count,
                    categories.id AS category_id,
                    categories.name AS category_name,
                    COALESCE(categories.color, parent_categories.color) AS category_color
                FROM matches
                -- Archived categories are never suggested: the form must not preselect
                -- something the API would reject on save.
                LEFT JOIN categories
                    ON categories.id = matches.latest_category_id
                    AND categories.is_deleted = false
                -- Children inherit the parent color, so the hint keeps the family color.
                LEFT JOIN categories AS parent_categories
                    ON parent_categories.id = categories.parent_id
                WHERE matches.position = 1
                ORDER BY matches.date DESC, matches.description ASC
                LIMIT @limit;
                """;

            command.Parameters.Add(new NpgsqlParameter("pattern", pattern));
            command.Parameters.Add(new NpgsqlParameter("type", NpgsqlDbType.Text)
            {
                Value = type is null ? DBNull.Value : type.Value.ToString()
            });
            command.Parameters.Add(new NpgsqlParameter("include_all_types", NpgsqlDbType.Boolean)
            {
                Value = includeAllTypes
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
                    UsageCount = (int)reader.GetInt64(2),
                    CategoryId = reader.IsDBNull(3) ? null : reader.GetGuid(3),
                    CategoryName = reader.IsDBNull(4) ? null : reader.GetString(4),
                    CategoryColor = reader.IsDBNull(5) ? null : reader.GetString(5)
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
