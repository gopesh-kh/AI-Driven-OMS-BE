using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Api.Migrations
{
    /// <inheritdoc />
    public partial class Day2Operations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_SupplierPrice",
                table: "SupplierPrice");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SupplierDeliveryMetric",
                table: "SupplierDeliveryMetric");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Supplier",
                table: "Supplier");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StockLimit",
                table: "StockLimit");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RuleDefinition",
                table: "RuleDefinition");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PurchaseOrder",
                table: "PurchaseOrder");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Product",
                table: "Product");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Movement",
                table: "Movement");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Balance",
                table: "Balance");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ApprovalRequest",
                table: "ApprovalRequest");

            migrationBuilder.RenameTable(
                name: "SupplierPrice",
                newName: "SupplierPrices");

            migrationBuilder.RenameTable(
                name: "SupplierDeliveryMetric",
                newName: "SupplierDeliveryMetrics");

            migrationBuilder.RenameTable(
                name: "Supplier",
                newName: "Suppliers");

            migrationBuilder.RenameTable(
                name: "StockLimit",
                newName: "StockLimits");

            migrationBuilder.RenameTable(
                name: "RuleDefinition",
                newName: "RuleDefinitions");

            migrationBuilder.RenameTable(
                name: "PurchaseOrder",
                newName: "PurchaseOrders");

            migrationBuilder.RenameTable(
                name: "Product",
                newName: "Products");

            migrationBuilder.RenameTable(
                name: "Movement",
                newName: "Movements");

            migrationBuilder.RenameTable(
                name: "Balance",
                newName: "Balances");

            migrationBuilder.RenameTable(
                name: "ApprovalRequest",
                newName: "ApprovalRequests");

            migrationBuilder.RenameIndex(
                name: "IX_SupplierPrice_SupplierId_ProductId_EffectiveFrom",
                table: "SupplierPrices",
                newName: "IX_SupplierPrices_SupplierId_ProductId_EffectiveFrom");

            migrationBuilder.RenameIndex(
                name: "IX_SupplierDeliveryMetric_SupplierId_RecordedAt",
                table: "SupplierDeliveryMetrics",
                newName: "IX_SupplierDeliveryMetrics_SupplierId_RecordedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Supplier_Name",
                table: "Suppliers",
                newName: "IX_Suppliers_Name");

            migrationBuilder.RenameIndex(
                name: "IX_StockLimit_ProductId_WarehouseId",
                table: "StockLimits",
                newName: "IX_StockLimits_ProductId_WarehouseId");

            migrationBuilder.RenameIndex(
                name: "IX_RuleDefinition_Kind_RuleVersion",
                table: "RuleDefinitions",
                newName: "IX_RuleDefinitions_Kind_RuleVersion");

            migrationBuilder.RenameIndex(
                name: "IX_PurchaseOrder_WarehouseId_Status",
                table: "PurchaseOrders",
                newName: "IX_PurchaseOrders_WarehouseId_Status");

            migrationBuilder.RenameIndex(
                name: "IX_PurchaseOrder_RequestReference",
                table: "PurchaseOrders",
                newName: "IX_PurchaseOrders_RequestReference");

            migrationBuilder.RenameIndex(
                name: "IX_Product_Sku",
                table: "Products",
                newName: "IX_Products_Sku");

            migrationBuilder.RenameIndex(
                name: "IX_Movement_WarehouseId_CreatedAt",
                table: "Movements",
                newName: "IX_Movements_WarehouseId_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Movement_Reference",
                table: "Movements",
                newName: "IX_Movements_Reference");

            migrationBuilder.RenameIndex(
                name: "IX_Balance_SiteId_ProductId",
                table: "Balances",
                newName: "IX_Balances_SiteId_ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_ApprovalRequest_Status_CreatedAt",
                table: "ApprovalRequests",
                newName: "IX_ApprovalRequests_Status_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_ApprovalRequest_RuleKind_ReferenceId",
                table: "ApprovalRequests",
                newName: "IX_ApprovalRequests_RuleKind_ReferenceId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SupplierPrices",
                table: "SupplierPrices",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SupplierDeliveryMetrics",
                table: "SupplierDeliveryMetrics",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Suppliers",
                table: "Suppliers",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StockLimits",
                table: "StockLimits",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RuleDefinitions",
                table: "RuleDefinitions",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PurchaseOrders",
                table: "PurchaseOrders",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Products",
                table: "Products",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Movements",
                table: "Movements",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Balances",
                table: "Balances",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ApprovalRequests",
                table: "ApprovalRequests",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CreditLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CycleCounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SnapshotQuantity = table.Column<int>(type: "int", nullable: false),
                    CountedQuantity = table.Column<int>(type: "int", nullable: false),
                    VarianceQuantity = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequestReference = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CycleCounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderedQuantity = table.Column<int>(type: "int", nullable: false),
                    ReservedQuantity = table.Column<int>(type: "int", nullable: false),
                    ShippedQuantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequestReference = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TransferOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceSiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceWarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DestinationSiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DestinationWarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    DispatchedQuantity = table.Column<int>(type: "int", nullable: false),
                    ReceivedQuantity = table.Column<int>(type: "int", nullable: false),
                    DiscrepancyQuantity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequestReference = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferOrders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email",
                table: "Customers",
                column: "Email",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CycleCounts_RequestReference",
                table: "CycleCounts",
                column: "RequestReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CycleCounts_WarehouseId_Status",
                table: "CycleCounts",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrders_RequestReference",
                table: "SalesOrders",
                column: "RequestReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrders_WarehouseId_Status",
                table: "SalesOrders",
                columns: new[] { "WarehouseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_TransferOrders_RequestReference",
                table: "TransferOrders",
                column: "RequestReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferOrders_SourceWarehouseId_Status",
                table: "TransferOrders",
                columns: new[] { "SourceWarehouseId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropTable(
                name: "CycleCounts");

            migrationBuilder.DropTable(
                name: "SalesOrders");

            migrationBuilder.DropTable(
                name: "TransferOrders");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Suppliers",
                table: "Suppliers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SupplierPrices",
                table: "SupplierPrices");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SupplierDeliveryMetrics",
                table: "SupplierDeliveryMetrics");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StockLimits",
                table: "StockLimits");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RuleDefinitions",
                table: "RuleDefinitions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PurchaseOrders",
                table: "PurchaseOrders");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Products",
                table: "Products");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Movements",
                table: "Movements");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Balances",
                table: "Balances");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ApprovalRequests",
                table: "ApprovalRequests");

            migrationBuilder.RenameTable(
                name: "Suppliers",
                newName: "Supplier");

            migrationBuilder.RenameTable(
                name: "SupplierPrices",
                newName: "SupplierPrice");

            migrationBuilder.RenameTable(
                name: "SupplierDeliveryMetrics",
                newName: "SupplierDeliveryMetric");

            migrationBuilder.RenameTable(
                name: "StockLimits",
                newName: "StockLimit");

            migrationBuilder.RenameTable(
                name: "RuleDefinitions",
                newName: "RuleDefinition");

            migrationBuilder.RenameTable(
                name: "PurchaseOrders",
                newName: "PurchaseOrder");

            migrationBuilder.RenameTable(
                name: "Products",
                newName: "Product");

            migrationBuilder.RenameTable(
                name: "Movements",
                newName: "Movement");

            migrationBuilder.RenameTable(
                name: "Balances",
                newName: "Balance");

            migrationBuilder.RenameTable(
                name: "ApprovalRequests",
                newName: "ApprovalRequest");

            migrationBuilder.RenameIndex(
                name: "IX_Suppliers_Name",
                table: "Supplier",
                newName: "IX_Supplier_Name");

            migrationBuilder.RenameIndex(
                name: "IX_SupplierPrices_SupplierId_ProductId_EffectiveFrom",
                table: "SupplierPrice",
                newName: "IX_SupplierPrice_SupplierId_ProductId_EffectiveFrom");

            migrationBuilder.RenameIndex(
                name: "IX_SupplierDeliveryMetrics_SupplierId_RecordedAt",
                table: "SupplierDeliveryMetric",
                newName: "IX_SupplierDeliveryMetric_SupplierId_RecordedAt");

            migrationBuilder.RenameIndex(
                name: "IX_StockLimits_ProductId_WarehouseId",
                table: "StockLimit",
                newName: "IX_StockLimit_ProductId_WarehouseId");

            migrationBuilder.RenameIndex(
                name: "IX_RuleDefinitions_Kind_RuleVersion",
                table: "RuleDefinition",
                newName: "IX_RuleDefinition_Kind_RuleVersion");

            migrationBuilder.RenameIndex(
                name: "IX_PurchaseOrders_WarehouseId_Status",
                table: "PurchaseOrder",
                newName: "IX_PurchaseOrder_WarehouseId_Status");

            migrationBuilder.RenameIndex(
                name: "IX_PurchaseOrders_RequestReference",
                table: "PurchaseOrder",
                newName: "IX_PurchaseOrder_RequestReference");

            migrationBuilder.RenameIndex(
                name: "IX_Products_Sku",
                table: "Product",
                newName: "IX_Product_Sku");

            migrationBuilder.RenameIndex(
                name: "IX_Movements_WarehouseId_CreatedAt",
                table: "Movement",
                newName: "IX_Movement_WarehouseId_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Movements_Reference",
                table: "Movement",
                newName: "IX_Movement_Reference");

            migrationBuilder.RenameIndex(
                name: "IX_Balances_SiteId_ProductId",
                table: "Balance",
                newName: "IX_Balance_SiteId_ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_ApprovalRequests_Status_CreatedAt",
                table: "ApprovalRequest",
                newName: "IX_ApprovalRequest_Status_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_ApprovalRequests_RuleKind_ReferenceId",
                table: "ApprovalRequest",
                newName: "IX_ApprovalRequest_RuleKind_ReferenceId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Supplier",
                table: "Supplier",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SupplierPrice",
                table: "SupplierPrice",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SupplierDeliveryMetric",
                table: "SupplierDeliveryMetric",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StockLimit",
                table: "StockLimit",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RuleDefinition",
                table: "RuleDefinition",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PurchaseOrder",
                table: "PurchaseOrder",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Product",
                table: "Product",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Movement",
                table: "Movement",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Balance",
                table: "Balance",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ApprovalRequest",
                table: "ApprovalRequest",
                column: "Id");
        }
    }
}
