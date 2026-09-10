using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FinTrack.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImproveImportSummaryAndAutomaticCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ExpenseAmount",
                table: "ImportBatches",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IncomeAmount",
                table: "ImportBatches",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "CreatedAt", "Name", "ParentCategoryId", "Type", "UserId" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 6, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Assinaturas e entretenimento", null, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("33333333-3333-3333-3333-333333333336"), new DateTime(2026, 6, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Saude", null, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 6, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Compras", null, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("33333333-3333-3333-3333-333333333338"), new DateTime(2026, 6, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Educacao", null, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("33333333-3333-3333-3333-333333333339"), new DateTime(2026, 6, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Seguros", null, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("33333333-3333-3333-3333-333333333340"), new DateTime(2026, 6, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Outros", null, "Expense", new Guid("11111111-1111-1111-1111-111111111111") }
                });

            migrationBuilder.InsertData(
                table: "CategoryKeywordRules",
                columns: new[] { "Id", "CategoryId", "CreatedAt", "IsActive", "Keyword", "Priority", "TransactionType", "UserId" },
                values: new object[,]
                {
                    { new Guid("55555555-5555-5555-5555-000000000001"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "ifood", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000002"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "restaurante", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000003"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "pizzaria", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000004"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "macromix", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000005"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "fardo", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000006"), new Guid("33333333-3333-3333-3333-333333333332"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "aliment", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000007"), new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "crunchyroll", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000008"), new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "youtube", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000009"), new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "spotify", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000010"), new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "amazonprime", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000011"), new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "steam", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000012"), new Guid("33333333-3333-3333-3333-333333333335"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "nuuvem", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000013"), new Guid("33333333-3333-3333-3333-333333333336"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "wellhub", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000014"), new Guid("33333333-3333-3333-3333-333333333339"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "seguro", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000015"), new Guid("33333333-3333-3333-3333-333333333338"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "uninter", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000016"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "mercadolivre", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000017"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "mercado*", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000018"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "amazon", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000019"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "modas", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000020"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "prata fina", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000021"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "floricultura", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("55555555-5555-5555-5555-000000000022"), new Guid("33333333-3333-3333-3333-333333333337"), new DateTime(2026, 7, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "shop ", 100, "Expense", new Guid("11111111-1111-1111-1111-111111111111") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333340"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000001"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000002"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000003"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000004"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000005"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000006"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000007"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000008"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000009"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000010"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000011"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000012"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000013"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000014"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000015"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000016"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000017"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000018"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000019"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000020"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000021"));

            migrationBuilder.DeleteData(
                table: "CategoryKeywordRules",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-000000000022"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333335"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333336"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333337"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333338"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333339"));

            migrationBuilder.DropColumn(
                name: "ExpenseAmount",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "IncomeAmount",
                table: "ImportBatches");
        }
    }
}
