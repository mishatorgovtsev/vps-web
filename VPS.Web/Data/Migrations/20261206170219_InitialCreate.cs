using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VPS.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "work_type",
                columns: table => new
                {
                    work_type_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_type", x => x.work_type_id);
                });

            migrationBuilder.CreateTable(
                name: "worker",
                columns: table => new
                {
                    worker_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    full_name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    position = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    employment_status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_worker", x => x.worker_id);
                });

            migrationBuilder.CreateTable(
                name: "stage_template",
                columns: table => new
                {
                    template_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    work_type_id = table.Column<int>(type: "INTEGER", nullable: false),
                    order_number = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    duration_days = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stage_template", x => x.template_id);
                    table.ForeignKey(
                        name: "FK_stage_template_work_type_work_type_id",
                        column: x => x.work_type_id,
                        principalTable: "work_type",
                        principalColumn: "work_type_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    login = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    password_hash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    worker_id = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.user_id);
                    table.ForeignKey(
                        name: "FK_users_worker_worker_id",
                        column: x => x.worker_id,
                        principalTable: "worker",
                        principalColumn: "worker_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "request",
                columns: table => new
                {
                    request_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    applicant_type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    applicant_name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    contact_person = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    object_address = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    work_type_id = table.Column<int>(type: "INTEGER", nullable: false),
                    comment = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    reject_reason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    processed_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    processed_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_request", x => x.request_id);
                    table.ForeignKey(
                        name: "FK_request_users_processed_by_user_id",
                        column: x => x.processed_by_user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_request_work_type_work_type_id",
                        column: x => x.work_type_id,
                        principalTable: "work_type",
                        principalColumn: "work_type_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project",
                columns: table => new
                {
                    project_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    request_id = table.Column<int>(type: "INTEGER", nullable: false),
                    foreman_id = table.Column<int>(type: "INTEGER", nullable: true),
                    accepted_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    completed_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project", x => x.project_id);
                    table.ForeignKey(
                        name: "FK_project_request_request_id",
                        column: x => x.request_id,
                        principalTable: "request",
                        principalColumn: "request_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_project_worker_foreman_id",
                        column: x => x.foreman_id,
                        principalTable: "worker",
                        principalColumn: "worker_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "project_stage",
                columns: table => new
                {
                    stage_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    project_id = table.Column<int>(type: "INTEGER", nullable: false),
                    order_number = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    duration_days = table.Column<int>(type: "INTEGER", nullable: false),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    planned_date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    actual_date = table.Column<DateOnly>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_stage", x => x.stage_id);
                    table.ForeignKey(
                        name: "FK_project_stage_project_project_id",
                        column: x => x.project_id,
                        principalTable: "project",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_project_foreman_id",
                table: "project",
                column: "foreman_id");

            migrationBuilder.CreateIndex(
                name: "IX_project_request_id",
                table: "project",
                column: "request_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_project_stage_project_id_order_number",
                table: "project_stage",
                columns: new[] { "project_id", "order_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_request_processed_by_user_id",
                table: "request",
                column: "processed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_request_status",
                table: "request",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_request_work_type_id",
                table: "request",
                column: "work_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_stage_template_work_type_id_order_number",
                table: "stage_template",
                columns: new[] { "work_type_id", "order_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_login",
                table: "users",
                column: "login",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_worker_id",
                table: "users",
                column: "worker_id");

            migrationBuilder.CreateIndex(
                name: "IX_work_type_name",
                table: "work_type",
                column: "name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_stage");

            migrationBuilder.DropTable(
                name: "stage_template");

            migrationBuilder.DropTable(
                name: "project");

            migrationBuilder.DropTable(
                name: "request");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "work_type");

            migrationBuilder.DropTable(
                name: "worker");
        }
    }
}
