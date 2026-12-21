using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clovance.ApiService.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "recurring_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    principal_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    to_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    frequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    interval = table.Column<int>(type: "integer", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    last_generated_date = table.Column<DateOnly>(type: "date", nullable: true),
                    next_occurrence_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    last_error_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", maxLength: 100, nullable: false),
                    modified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by = table.Column<Guid>(type: "uuid", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recurring_transactions", x => x.id);
                    table.CheckConstraint("ck_recurring_transactions_accounts_valid", "((type IN ('Transfer', 'LoanPayment') AND to_account_id IS NOT NULL AND to_account_id <> account_id) OR (type IN ('Income', 'Expense') AND to_account_id IS NULL))");
                    table.CheckConstraint("ck_recurring_transactions_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_recurring_transactions_end_date_valid", "end_date IS NULL OR end_date >= start_date");
                    table.CheckConstraint("ck_recurring_transactions_frequency_is_valid", "frequency IN ('Daily', 'Weekly', 'Monthly', 'Yearly')");
                    table.CheckConstraint("ck_recurring_transactions_interval_positive", "interval > 0");
                    table.CheckConstraint("ck_recurring_transactions_principal_amount_valid", "(type = 'LoanPayment' AND principal_amount > 0 AND principal_amount <= amount) OR (type <> 'LoanPayment' AND principal_amount IS NULL)");
                    table.CheckConstraint("ck_recurring_transactions_status_is_valid", "status IN ('Active', 'Paused', 'NeedsAttention', 'Completed')");
                    table.CheckConstraint("ck_recurring_transactions_transfer_without_category", "type <> 'Transfer' OR category_id IS NULL");
                    table.CheckConstraint("ck_recurring_transactions_type_is_valid", "type IN ('Income', 'Expense', 'Transfer', 'LoanPayment')");
                    table.ForeignKey(
                        name: "fk_recurring_transactions_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recurring_transactions_accounts_to_account_id",
                        column: x => x.to_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recurring_transactions_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_recurring_transactions_account_id",
                table: "recurring_transactions",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_recurring_transactions_category_id",
                table: "recurring_transactions",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_recurring_transactions_status_next_occurrence_date",
                table: "recurring_transactions",
                columns: new[] { "status", "next_occurrence_date" });

            migrationBuilder.CreateIndex(
                name: "ix_recurring_transactions_to_account_id",
                table: "recurring_transactions",
                column: "to_account_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "recurring_transactions");
        }
    }
}
