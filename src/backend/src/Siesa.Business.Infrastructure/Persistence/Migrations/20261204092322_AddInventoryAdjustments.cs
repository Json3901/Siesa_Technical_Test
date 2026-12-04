using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Siesa.Business.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inventory_adjustments",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventory_adjustments", x => x.id);
                    table.CheckConstraint("ck_inventory_adjustments_quantity", "quantity > 0");
                    table.CheckConstraint("ck_inventory_adjustments_reason", "length(trim(reason)) > 0");
                    table.CheckConstraint("ck_inventory_adjustments_type", "type IN ('In', 'Out')");
                    table.CheckConstraint("ck_inventory_adjustments_unit_cost", "unit_cost >= 0");
                    table.ForeignKey(
                        name: "fk_inventory_adjustments_products_product_id",
                        column: x => x.product_id,
                        principalSchema: "catalog",
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_inventory_adjustment_id",
                schema: "inventory",
                table: "stock_movements",
                column: "inventory_adjustment_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_adjustments_product_id",
                schema: "inventory",
                table: "inventory_adjustments",
                column: "product_id");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_inventory_adjustments_inventory_adjustment_",
                schema: "inventory",
                table: "stock_movements",
                column: "inventory_adjustment_id",
                principalSchema: "inventory",
                principalTable: "inventory_adjustments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_inventory_adjustments_inventory_adjustment_",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "inventory_adjustments",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_inventory_adjustment_id",
                schema: "inventory",
                table: "stock_movements");
        }
    }
}
