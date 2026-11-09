using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace K.Fixer.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "admin_users",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    gid = table.Column<Guid>(type: "uuid", nullable: false),
                    user_name = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    password = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    full_name = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_users", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "company",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    name = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    tax_id = table.Column<string>(
                        type: "character varying(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    contact_email = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    contact_phone = table.Column<string>(
                        type: "character varying(25)",
                        maxLength: 25,
                        nullable: true
                    ),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    gid = table.Column<Guid>(type: "uuid", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    modified_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    modified_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "maintenance_priority_dict",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    priority = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    name_pl = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    name_en = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_priority_dict", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "maintenance_requests",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    building_id = table.Column<long>(type: "bigint", nullable: false),
                    assigned_to_id = table.Column<long>(type: "bigint", nullable: false),
                    title = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    description = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: false
                    ),
                    status = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    priority = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    resolution_note = table.Column<string>(
                        type: "character varying(2000)",
                        maxLength: 2000,
                        nullable: true
                    ),
                    start_date_at_utc = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    end_date_at_utc = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    gid = table.Column<Guid>(type: "uuid", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    modified_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    modified_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_requests", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "maintenance_requests_change_status_log",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    maintenance_request_id = table.Column<long>(type: "bigint", nullable: false),
                    old_status = table.Column<string>(type: "text", nullable: false),
                    new_status = table.Column<string>(type: "text", nullable: false),
                    change_date_at_utc = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    gid = table.Column<Guid>(type: "uuid", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    modified_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    modified_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_requests_change_status_log", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "maintenance_status_dict",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    name_pl = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    name_en = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_status_dict", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "role_dict",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    role = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    name_pl = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    name_en = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_dict", x => x.id);
                }
            );

            migrationBuilder.CreateTable(
                name: "building",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    name = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false
                    ),
                    address = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    company_id = table.Column<long>(type: "bigint", nullable: false),
                    gid = table.Column<Guid>(type: "uuid", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    modified_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    modified_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_building", x => x.id);
                    table.ForeignKey(
                        name: "FK_building_company_company_id",
                        column: x => x.company_id,
                        principalTable: "company",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    email = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    full_name = table.Column<string>(
                        type: "character varying(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    password = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_locked = table.Column<bool>(type: "boolean", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    company_id = table.Column<long>(type: "bigint", nullable: false),
                    gid = table.Column<Guid>(type: "uuid", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    modified_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    modified_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.ForeignKey(
                        name: "FK_users_company_company_id",
                        column: x => x.company_id,
                        principalTable: "company",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "resident_building_assignments",
                columns: table => new
                {
                    id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    building_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    from_date = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    to_date = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    gid = table.Column<Guid>(type: "uuid", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    modified_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                    modified_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(
                        type: "timestamp with time zone",
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resident_building_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_resident_building_assignments_building_building_id",
                        column: x => x.building_id,
                        principalTable: "building",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_resident_building_assignments_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_admin_users_user_name",
                table: "admin_users",
                column: "user_name",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_company_id",
                table: "building",
                column: "company_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_company_id_name",
                table: "building",
                columns: new[] { "company_id", "name" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_created_at",
                table: "building",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_created_by_user_id",
                table: "building",
                column: "created_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_gid",
                table: "building",
                column: "gid",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_modified_at",
                table: "building",
                column: "modified_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_building_modified_by_user_id",
                table: "building",
                column: "modified_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_contact_phone",
                table: "company",
                column: "contact_phone"
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_created_at",
                table: "company",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_created_by_user_id",
                table: "company",
                column: "created_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_gid",
                table: "company",
                column: "gid",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_modified_at",
                table: "company",
                column: "modified_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_modified_by_user_id",
                table: "company",
                column: "modified_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_name",
                table: "company",
                column: "name",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_company_tax_id",
                table: "company",
                column: "tax_id",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_priority_dict_priority",
                table: "maintenance_priority_dict",
                column: "priority",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_assigned_to_id",
                table: "maintenance_requests",
                column: "assigned_to_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_building_id",
                table: "maintenance_requests",
                column: "building_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_created_at",
                table: "maintenance_requests",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_created_by_user_id",
                table: "maintenance_requests",
                column: "created_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_gid",
                table: "maintenance_requests",
                column: "gid",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_modified_at",
                table: "maintenance_requests",
                column: "modified_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_modified_by_user_id",
                table: "maintenance_requests",
                column: "modified_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_status",
                table: "maintenance_requests",
                column: "status"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_change_status_log_created_at",
                table: "maintenance_requests_change_status_log",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_change_status_log_created_by_user_id",
                table: "maintenance_requests_change_status_log",
                column: "created_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_change_status_log_gid",
                table: "maintenance_requests_change_status_log",
                column: "gid",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_change_status_log_maintenance_request_~",
                table: "maintenance_requests_change_status_log",
                column: "maintenance_request_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_change_status_log_modified_at",
                table: "maintenance_requests_change_status_log",
                column: "modified_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_requests_change_status_log_modified_by_user_id",
                table: "maintenance_requests_change_status_log",
                column: "modified_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_status_dict_status",
                table: "maintenance_status_dict",
                column: "status",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_building_id",
                table: "resident_building_assignments",
                column: "building_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_created_at",
                table: "resident_building_assignments",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_created_by_user_id",
                table: "resident_building_assignments",
                column: "created_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_gid",
                table: "resident_building_assignments",
                column: "gid",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_modified_at",
                table: "resident_building_assignments",
                column: "modified_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_modified_by_user_id",
                table: "resident_building_assignments",
                column: "modified_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_user_id",
                table: "resident_building_assignments",
                column: "user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_user_id_from_date",
                table: "resident_building_assignments",
                columns: new[] { "user_id", "from_date" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_resident_building_assignments_user_id_to_date",
                table: "resident_building_assignments",
                columns: new[] { "user_id", "to_date" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_role_dict_role",
                table: "role_dict",
                column: "role",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_company_id",
                table: "users",
                column: "company_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_created_at",
                table: "users",
                column: "created_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_created_by_user_id",
                table: "users",
                column: "created_by_user_id"
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_gid",
                table: "users",
                column: "gid",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_modified_at",
                table: "users",
                column: "modified_at"
            );

            migrationBuilder.CreateIndex(
                name: "IX_users_modified_by_user_id",
                table: "users",
                column: "modified_by_user_id"
            );

            migrationBuilder.CreateIndex(name: "IX_users_role", table: "users", column: "role");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "admin_users");

            migrationBuilder.DropTable(name: "maintenance_priority_dict");

            migrationBuilder.DropTable(name: "maintenance_requests");

            migrationBuilder.DropTable(name: "maintenance_requests_change_status_log");

            migrationBuilder.DropTable(name: "maintenance_status_dict");

            migrationBuilder.DropTable(name: "resident_building_assignments");

            migrationBuilder.DropTable(name: "role_dict");

            migrationBuilder.DropTable(name: "building");

            migrationBuilder.DropTable(name: "users");

            migrationBuilder.DropTable(name: "company");
        }
    }
}
