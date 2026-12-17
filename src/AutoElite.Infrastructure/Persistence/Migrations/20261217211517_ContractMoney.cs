using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoElite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContractMoney : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "birth_date",
                table: "users",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "default_schedule_template_id",
                table: "school_settings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "notify_curator_of_overdue",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "payment_reminder_days_before",
                table: "school_settings",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<bool>(
                name: "remind_on_due_date",
                table: "school_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "pending_refund_amount_amount",
                table: "payments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "pending_refund_amount_currency",
                table: "payments",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "provider",
                table: "payments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "receipt_number",
                table: "payments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "refunded_amount_amount",
                table: "payments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "refunded_amount_currency",
                table: "payments",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "service_sent_receipt",
                table: "payments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "settlement_receipt_sent_at_utc",
                table: "payments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "theory_price_amount",
                table: "courses",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "theory_price_currency",
                table: "courses",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "course_price_amount",
                table: "contracts",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "course_price_currency",
                table: "contracts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "customer_kind",
                table: "contracts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Student");

            migrationBuilder.AddColumn<string>(
                name: "customer_organization",
                table: "contracts",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_person",
                table: "contracts",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "discount",
                table: "contracts",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount_amount",
                table: "contracts",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "discount_amount_currency",
                table: "contracts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "is_student_minor",
                table: "contracts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "representative",
                table: "contracts",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "theory_share",
                table: "contracts",
                type: "numeric(9,8)",
                precision: 9,
                scale: 8,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "additional_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    unit = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    price_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    price_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_additional_services", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "contract_installments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reminded_on = table.Column<DateOnly>(type: "date", nullable: true),
                    overdue_reported_on = table.Column<DateOnly>(type: "date", nullable: true),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contract_installments", x => x.id);
                    table.ForeignKey(
                        name: "fk_contract_installments_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "discounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    percent = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    scope = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    amount_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_discounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_gateway_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    account_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    protected_secret_key = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    secret_key_hint = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    protected_webhook_secret = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    is_test_mode = table.Column<bool>(type: "boolean", nullable: false),
                    checked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    receipts_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    tax_system = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    vat_rate = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    send_settlement_receipts = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    singleton = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_gateway_settings", x => x.id);
                    table.CheckConstraint("ck_payment_gateway_settings_singleton", "singleton");
                });

            migrationBuilder.CreateTable(
                name: "payment_refunds",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    method = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    external_reference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    failed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    amount_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_refunds", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_refunds_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_refunds_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_refunds_user_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_refunds_user_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_schedule_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    custom_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    modified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parts = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_schedule_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "contract_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    unit = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    is_provided = table.Column<bool>(type: "boolean", nullable: false),
                    added_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_price_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    unit_price_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contract_services", x => x.id);
                    table.ForeignKey(
                        name: "fk_contract_services_additional_services_service_id",
                        column: x => x.service_id,
                        principalTable: "additional_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_contract_services_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_contract_installments_contract_id_number",
                table: "contract_installments",
                columns: new[] { "contract_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contract_installments_due_date",
                table: "contract_installments",
                column: "due_date");

            migrationBuilder.CreateIndex(
                name: "ix_contract_services_contract_id",
                table: "contract_services",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "ix_contract_services_service_id",
                table: "contract_services",
                column: "service_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_gateway_settings_singleton",
                table: "payment_gateway_settings",
                column: "singleton",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_refunds_contract_id",
                table: "payment_refunds",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_refunds_external_reference",
                table: "payment_refunds",
                column: "external_reference");

            migrationBuilder.CreateIndex(
                name: "ix_payment_refunds_payment_id",
                table: "payment_refunds",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_refunds_requested_by_user_id",
                table: "payment_refunds",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_refunds_status",
                table: "payment_refunds",
                column: "status",
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_payment_refunds_student_id",
                table: "payment_refunds",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_schedule_templates_code",
                table: "payment_schedule_templates",
                column: "code",
                unique: true,
                filter: "code IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_payment_schedule_templates_sort_order",
                table: "payment_schedule_templates",
                column: "sort_order");

            // The built-in payment schedule templates; their identifiers are fixed, see BuiltInScheduleTemplates.
            migrationBuilder.Sql("""
                INSERT INTO payment_schedule_templates (id, code, kind, sort_order, is_hidden, parts, created_at_utc)
                VALUES
                    ('0193c0de-0003-7000-8000-000000000001', 'AtOnce', 'Parts', 1, FALSE,
                        '[{"OffsetDays": 0, "OffsetMonths": 0, "SharePercent": 100}]', now()),
                    ('0193c0de-0003-7000-8000-000000000002', 'Halves', 'Parts', 2, FALSE,
                        '[{"OffsetDays": 0, "OffsetMonths": 0, "SharePercent": 50}, '
                        '{"OffsetDays": 30, "OffsetMonths": 0, "SharePercent": 50}]', now()),
                    ('0193c0de-0003-7000-8000-000000000003', 'ThreeParts', 'Parts', 3, FALSE,
                        '[{"OffsetDays": 0, "OffsetMonths": 0, "SharePercent": 40}, '
                        '{"OffsetDays": 0, "OffsetMonths": 1, "SharePercent": 30}, '
                        '{"OffsetDays": 0, "OffsetMonths": 2, "SharePercent": 30}]', now()),
                    ('0193c0de-0003-7000-8000-000000000004', 'Monthly', 'Monthly', 4, TRUE, '[]', now());
                """);

            // Contracts drawn up before: the price was the course price, with no discount or services, and the
            // theory share follows the hours of the course.
            migrationBuilder.Sql("""
                UPDATE contracts AS contract
                SET course_price_amount = contract.price_amount,
                    course_price_currency = contract.price_currency,
                    discount_amount_currency = contract.price_currency,
                    theory_share = CASE WHEN course.theory_hours + course.practice_hours > 0
                        THEN round(course.theory_hours::numeric / (course.theory_hours + course.practice_hours), 8)
                        ELSE 0 END
                FROM courses AS course
                WHERE course.id = contract.course_id;
                """);

            // Payments recorded before: a refunded payment was returned in full, and that refund becomes a record of
            // its own, so that reports count refunds from one place.
            migrationBuilder.Sql("""
                UPDATE payments
                SET refunded_amount_currency = amount_currency,
                    pending_refund_amount_currency = amount_currency,
                    refunded_amount_amount = CASE WHEN status = 'Refunded' THEN amount_amount ELSE 0 END;

                INSERT INTO payment_refunds (
                    id, payment_id, contract_id, student_id, method, reason, status, requested_by_user_id,
                    requested_at_utc, completed_at_utc, amount_amount, amount_currency, created_at_utc)
                SELECT gen_random_uuid(), id, contract_id, student_id, method, COALESCE(reason, '-'), 'Completed',
                    COALESCE(registered_by_user_id, student_id), refunded_at_utc, refunded_at_utc, amount_amount,
                    amount_currency, refunded_at_utc
                FROM payments
                WHERE status = 'Refunded' AND refunded_at_utc IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contract_installments");

            migrationBuilder.DropTable(
                name: "contract_services");

            migrationBuilder.DropTable(
                name: "discounts");

            migrationBuilder.DropTable(
                name: "payment_gateway_settings");

            migrationBuilder.DropTable(
                name: "payment_refunds");

            migrationBuilder.DropTable(
                name: "payment_schedule_templates");

            migrationBuilder.DropTable(
                name: "additional_services");

            migrationBuilder.DropColumn(
                name: "birth_date",
                table: "users");

            migrationBuilder.DropColumn(
                name: "default_schedule_template_id",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "notify_curator_of_overdue",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "payment_reminder_days_before",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "remind_on_due_date",
                table: "school_settings");

            migrationBuilder.DropColumn(
                name: "pending_refund_amount_amount",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "pending_refund_amount_currency",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "provider",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "receipt_number",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "refunded_amount_amount",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "refunded_amount_currency",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "service_sent_receipt",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "settlement_receipt_sent_at_utc",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "theory_price_amount",
                table: "courses");

            migrationBuilder.DropColumn(
                name: "theory_price_currency",
                table: "courses");

            migrationBuilder.DropColumn(
                name: "course_price_amount",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "course_price_currency",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "customer_kind",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "customer_organization",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "customer_person",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "discount",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "discount_amount_amount",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "discount_amount_currency",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "is_student_minor",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "representative",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "theory_share",
                table: "contracts");
        }
    }
}
