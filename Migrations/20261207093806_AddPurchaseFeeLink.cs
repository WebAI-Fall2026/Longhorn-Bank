using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LonghornBank.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseFeeLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FeeTransactionID",
                table: "StockPurchases",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockPurchases_FeeTransactionID",
                table: "StockPurchases",
                column: "FeeTransactionID",
                unique: true,
                filter: "[FeeTransactionID] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_StockPurchases_Transactions_FeeTransactionID",
                table: "StockPurchases",
                column: "FeeTransactionID",
                principalTable: "Transactions",
                principalColumn: "TransactionID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockPurchases_Transactions_FeeTransactionID",
                table: "StockPurchases");

            migrationBuilder.DropIndex(
                name: "IX_StockPurchases_FeeTransactionID",
                table: "StockPurchases");

            migrationBuilder.DropColumn(
                name: "FeeTransactionID",
                table: "StockPurchases");
        }
    }
}
