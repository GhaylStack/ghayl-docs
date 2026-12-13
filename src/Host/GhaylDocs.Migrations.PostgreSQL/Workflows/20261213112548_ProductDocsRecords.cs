using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylDocs.Migrations.PostgreSQL.Workflows;

/// <inheritdoc />
public partial class _20261213112548_ProductDocsRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Attachments_TenantId_RequestId",
            schema: "workflows",
            table: "Attachments");

        migrationBuilder.AddColumn<string>(
            name: "Digest",
            schema: "workflows",
            table: "Attachments",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LetterVersion",
            schema: "workflows",
            table: "Attachments",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OcrText",
            schema: "workflows",
            table: "Attachments",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Letters",
            schema: "workflows",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                SubmissionKey = table.Column<Guid>(type: "uuid", nullable: false),
                RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                Party = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Reference = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                Number = table.Column<string>(type: "text", nullable: false),
                RegisterYear = table.Column<int>(type: "integer", nullable: false),
                Sequence = table.Column<int>(type: "integer", nullable: false),
                Outgoing = table.Column<bool>(type: "boolean", nullable: false),
                Classification = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                SearchText = table.Column<string>(type: "text", nullable: false),
                ResponseRequired = table.Column<bool>(type: "boolean", nullable: false),
                ReferredTo = table.Column<Guid>(type: "uuid", nullable: true),
                Acknowledged = table.Column<bool>(type: "boolean", nullable: false),
                Closed = table.Column<bool>(type: "boolean", nullable: false),
                Due = table.Column<DateOnly>(type: "date", nullable: false),
                ReplyTo = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastModifiedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Letters", x => x.Id);
                table.UniqueConstraint("AK_Letters_TenantId_Id", x => new { x.TenantId, x.Id });
                table.ForeignKey(
                    name: "FK_Letters_Letters_TenantId_ReplyTo",
                    columns: x => new { x.TenantId, x.ReplyTo },
                    principalSchema: "workflows",
                    principalTable: "Letters",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Letters_Requests_TenantId_RequestId",
                    columns: x => new { x.TenantId, x.RequestId },
                    principalSchema: "workflows",
                    principalTable: "Requests",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Attachments_TenantId_RequestId_LetterVersion",
            schema: "workflows",
            table: "Attachments",
            columns: new[] { "TenantId", "RequestId", "LetterVersion" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_Number",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "Number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_Outgoing_RegisterYear_Sequence",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "Outgoing", "RegisterYear", "Sequence" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_ReferredTo_Due",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "ReferredTo", "Due" });

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_ReplyTo",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "ReplyTo" });

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_RequesterId_SubmissionKey",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "RequesterId", "SubmissionKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_RequestId",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "RequestId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Letters",
            schema: "workflows");

        migrationBuilder.DropIndex(
            name: "IX_Attachments_TenantId_RequestId_LetterVersion",
            schema: "workflows",
            table: "Attachments");

        migrationBuilder.DropColumn(
            name: "Digest",
            schema: "workflows",
            table: "Attachments");

        migrationBuilder.DropColumn(
            name: "LetterVersion",
            schema: "workflows",
            table: "Attachments");

        migrationBuilder.DropColumn(
            name: "OcrText",
            schema: "workflows",
            table: "Attachments");

        migrationBuilder.CreateIndex(
            name: "IX_Attachments_TenantId_RequestId",
            schema: "workflows",
            table: "Attachments",
            columns: new[] { "TenantId", "RequestId" });
    }
}
