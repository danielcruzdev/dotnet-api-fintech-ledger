using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FintechLedger.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class SupportDecimalMonetaryValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "amount",
                table: "entries",
                type: "numeric(21,2)",
                precision: 21,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "total_debits",
                table: "balances",
                type: "numeric(21,2)",
                precision: 21,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "total_credits",
                table: "balances",
                type: "numeric(21,2)",
                precision: 21,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "on_hold",
                table: "balances",
                type: "numeric(21,2)",
                precision: 21,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "available",
                table: "balances",
                type: "numeric(21,2)",
                precision: 21,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.Sql(
                """
                UPDATE entries
                SET amount = amount / 100;

                UPDATE balances
                SET available = available / 100,
                    on_hold = on_hold / 100,
                    total_credits = total_credits / 100,
                    total_debits = total_debits / 100;
                """);

            migrationBuilder.UpdateData(
                table: "balances",
                keyColumn: "account_id",
                keyValue: new Guid("01945f5d-ec00-7000-8000-000000000001"),
                columns: new[] { "available", "on_hold", "total_credits", "total_debits" },
                values: new object[] { 0m, 0m, 0m, 0m });

            migrationBuilder.UpdateData(
                table: "balances",
                keyColumn: "account_id",
                keyValue: new Guid("01945f5d-ec00-7000-8000-000000000002"),
                columns: new[] { "available", "on_hold", "total_credits", "total_debits" },
                values: new object[] { 0m, 0m, 0m, 0m });

            migrationBuilder.UpdateData(
                table: "balances",
                keyColumn: "account_id",
                keyValue: new Guid("01945f5d-ec00-7000-8000-000000000003"),
                columns: new[] { "available", "on_hold", "total_credits", "total_debits" },
                values: new object[] { 0m, 0m, 0m, 0m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE entries
                SET amount = amount * 100;

                UPDATE balances
                SET available = available * 100,
                    on_hold = on_hold * 100,
                    total_credits = total_credits * 100,
                    total_debits = total_debits * 100;
                """);

            migrationBuilder.AlterColumn<long>(
                name: "amount",
                table: "entries",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(21,2)",
                oldPrecision: 21,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "total_debits",
                table: "balances",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(21,2)",
                oldPrecision: 21,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "total_credits",
                table: "balances",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(21,2)",
                oldPrecision: 21,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "on_hold",
                table: "balances",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(21,2)",
                oldPrecision: 21,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "available",
                table: "balances",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(21,2)",
                oldPrecision: 21,
                oldScale: 2);

            migrationBuilder.UpdateData(
                table: "balances",
                keyColumn: "account_id",
                keyValue: new Guid("01945f5d-ec00-7000-8000-000000000001"),
                columns: new[] { "available", "on_hold", "total_credits", "total_debits" },
                values: new object[] { 0L, 0L, 0L, 0L });

            migrationBuilder.UpdateData(
                table: "balances",
                keyColumn: "account_id",
                keyValue: new Guid("01945f5d-ec00-7000-8000-000000000002"),
                columns: new[] { "available", "on_hold", "total_credits", "total_debits" },
                values: new object[] { 0L, 0L, 0L, 0L });

            migrationBuilder.UpdateData(
                table: "balances",
                keyColumn: "account_id",
                keyValue: new Guid("01945f5d-ec00-7000-8000-000000000003"),
                columns: new[] { "available", "on_hold", "total_credits", "total_debits" },
                values: new object[] { 0L, 0L, 0L, 0L });
        }
    }
}
