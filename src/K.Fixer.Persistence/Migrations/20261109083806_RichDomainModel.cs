using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace K.Fixer.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RichDomainModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "role",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text"
            );

            migrationBuilder.AlterColumn<string>(
                name: "old_status",
                table: "maintenance_requests_change_status_log",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text"
            );

            migrationBuilder.AlterColumn<string>(
                name: "new_status",
                table: "maintenance_requests_change_status_log",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text"
            );

            migrationBuilder.AlterColumn<long>(
                name: "assigned_to_id",
                table: "maintenance_requests",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint"
            );

            migrationBuilder.AddColumn<long>(
                name: "reported_by_id",
                table: "maintenance_requests",
                type: "bigint",
                nullable: false,
                defaultValue: 0L
            );

            // xmin (the concurrency token) is a PostgreSQL system column: nothing to add.

            // Data written by the previous version:
            // - "no technician" was stored as 0, which a foreign key cannot hold;
            // - the reporter was only in created_by_user_id;
            // - building_id was never set when a resident reported a request (0): take the building the reporter
            //   lived in when they reported it, falling back to their latest assignment.
            migrationBuilder.Sql(
                """
                UPDATE maintenance_requests SET assigned_to_id = NULL WHERE assigned_to_id = 0;

                UPDATE maintenance_requests SET reported_by_id = created_by_user_id WHERE created_by_user_id IS NOT NULL;

                UPDATE maintenance_requests r
                SET building_id = (
                    SELECT a.building_id
                    FROM resident_building_assignments a
                    WHERE a.user_id = r.reported_by_id
                    ORDER BY (a.from_date <= r.created_at AND (a.to_date IS NULL OR a.to_date > r.created_at)) DESC,
                             a.from_date DESC
                    LIMIT 1)
                WHERE r.building_id = 0;

                DO $$
                DECLARE orphans integer;
                BEGIN
                    SELECT count(*) INTO orphans
                    FROM maintenance_requests r
                    WHERE NOT EXISTS (SELECT 1 FROM users u WHERE u.id = r.reported_by_id)
                       OR NOT EXISTS (SELECT 1 FROM building b WHERE b.id = r.building_id);
                    IF orphans > 0 THEN
                        RAISE EXCEPTION 'RichDomainModel: % maintenance request(s) have no known reporter or building. Fix them by hand (reported_by_id, building_id) and run the migration again.', orphans;
                    END IF;
                END $$;
                """
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_reported_by_id",
                table: "maintenance_requests",
                column: "reported_by_id"
            );

            migrationBuilder.AddForeignKey(
                name: "FK_maintenance_requests_building_building_id",
                table: "maintenance_requests",
                column: "building_id",
                principalTable: "building",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict
            );

            migrationBuilder.AddForeignKey(
                name: "FK_maintenance_requests_users_assigned_to_id",
                table: "maintenance_requests",
                column: "assigned_to_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict
            );

            migrationBuilder.AddForeignKey(
                name: "FK_maintenance_requests_users_reported_by_id",
                table: "maintenance_requests",
                column: "reported_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict
            );

            migrationBuilder.AddForeignKey(
                name: "FK_maintenance_requests_change_status_log_maintenance_requests~",
                table: "maintenance_requests_change_status_log",
                column: "maintenance_request_id",
                principalTable: "maintenance_requests",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_maintenance_requests_building_building_id",
                table: "maintenance_requests"
            );

            migrationBuilder.DropForeignKey(
                name: "FK_maintenance_requests_users_assigned_to_id",
                table: "maintenance_requests"
            );

            migrationBuilder.DropForeignKey(
                name: "FK_maintenance_requests_users_reported_by_id",
                table: "maintenance_requests"
            );

            migrationBuilder.DropForeignKey(
                name: "FK_maintenance_requests_change_status_log_maintenance_requests~",
                table: "maintenance_requests_change_status_log"
            );

            migrationBuilder.DropIndex(
                name: "IX_maintenance_requests_reported_by_id",
                table: "maintenance_requests"
            );

            migrationBuilder.DropColumn(name: "reported_by_id", table: "maintenance_requests");

            migrationBuilder.AlterColumn<string>(
                name: "role",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50
            );

            migrationBuilder.AlterColumn<string>(
                name: "old_status",
                table: "maintenance_requests_change_status_log",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50
            );

            migrationBuilder.AlterColumn<string>(
                name: "new_status",
                table: "maintenance_requests_change_status_log",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50
            );

            migrationBuilder.AlterColumn<long>(
                name: "assigned_to_id",
                table: "maintenance_requests",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true
            );
        }
    }
}
