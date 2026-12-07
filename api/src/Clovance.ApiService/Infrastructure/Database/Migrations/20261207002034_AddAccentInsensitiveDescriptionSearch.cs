using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clovance.ApiService.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddAccentInsensitiveDescriptionSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_transactions_description",
                table: "transactions");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            // unaccent() is STABLE because the dictionary can be reloaded at runtime, which
            // makes it unusable in an index expression. Wrapping it in an IMMUTABLE function
            // is the documented workaround and lets the trigram index normalise accents.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION public.f_unaccent(text)
                    RETURNS text
                    LANGUAGE sql
                    IMMUTABLE
                    PARALLEL SAFE
                    STRICT
                    AS $$ SELECT public.unaccent('public.unaccent', $1) $$;

                CREATE INDEX ix_transactions_description_unaccent
                    ON transactions
                    USING gin (lower(public.f_unaccent(description)) gin_trgm_ops);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop the wrapper before the extension: the function depends on unaccent().
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ix_transactions_description_unaccent;
                DROP FUNCTION IF EXISTS public.f_unaccent(text);
                """);

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_description",
                table: "transactions",
                column: "description")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }
    }
}
