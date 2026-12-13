using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylDocs.Migrations.PostgreSQL.Workflows;

/// <inheritdoc />
public partial class OrganizationRegisters : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Letters_TenantId_Outgoing_RegisterYear_Sequence",
            schema: "workflows",
            table: "Letters");

        migrationBuilder.AddColumn<int>(
            name: "RegisterCode",
            schema: "workflows",
            table: "Letters",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "RegisterRootId",
            schema: "workflows",
            table: "Letters",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Letters_RegisterSequence",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "RegisterRootId", "Outgoing", "RegisterYear", "Sequence" },
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_RegisterCode",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "RegisterCode" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM workflows."Letters" WHERE "RegisterRootId" IS NOT NULL) THEN
                    RAISE EXCEPTION 'Organization numbers exist. Restore the matched pre-upgrade backup.';
                END IF;
            END $$;
            """);

        migrationBuilder.DropIndex(
            name: "IX_Letters_RegisterSequence",
            schema: "workflows",
            table: "Letters");

        migrationBuilder.DropIndex(
            name: "IX_Letters_TenantId_RegisterCode",
            schema: "workflows",
            table: "Letters");

        migrationBuilder.DropColumn(
            name: "RegisterCode",
            schema: "workflows",
            table: "Letters");

        migrationBuilder.DropColumn(
            name: "RegisterRootId",
            schema: "workflows",
            table: "Letters");

        migrationBuilder.CreateIndex(
            name: "IX_Letters_TenantId_Outgoing_RegisterYear_Sequence",
            schema: "workflows",
            table: "Letters",
            columns: new[] { "TenantId", "Outgoing", "RegisterYear", "Sequence" },
            unique: true);
    }
}
