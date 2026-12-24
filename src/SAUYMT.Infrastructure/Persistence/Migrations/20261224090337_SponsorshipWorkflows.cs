using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAUYMT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SponsorshipWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChecklistItems_EventId",
                table: "ChecklistItems");

            migrationBuilder.AddColumn<Guid>(
                name: "OperationKey",
                table: "WorkItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipOpportunityId",
                table: "WorkItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipRequestId",
                table: "WorkItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkItemId",
                table: "Documents",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorObligationId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipAgreementId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipDeliveryId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipInteractionId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipOpportunityId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SponsorshipRequestId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSponsorship",
                table: "Committees",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSponsorship",
                table: "ChecklistItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Companies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Sector = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Website = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Email = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Phone = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    LinkedIn = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    City = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Address = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    PotentialSupport = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    LastContactAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceCommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TermId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Benefits = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    NeedsReview = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipRequests_Committees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "Committees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipRequests_Events_EventId_SourceCommitteeId_TermId",
                        columns: x => new { x.EventId, x.SourceCommitteeId, x.TermId },
                        principalTable: "Events",
                        principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompanyAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompanyAssignments_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompanyAssignments_Members_UserId",
                        column: x => x.UserId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompanyContacts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Department = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Position = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Email = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Phone = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    LinkedIn = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PreferredMethod = table.Column<int>(type: "integer", nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyContacts", x => x.Id);
                    table.UniqueConstraint("AK_CompanyContacts_Id_CompanyId", x => new { x.Id, x.CompanyId });
                    table.ForeignKey(
                        name: "FK_CompanyContacts_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipRequestAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipRequestAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipRequestAssignments_Members_UserId",
                        column: x => x.UserId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipRequestAssignments_SponsorshipRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "SponsorshipRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipRequestItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Target = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Unit = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Currency = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipRequestItems", x => x.Id);
                    table.CheckConstraint("CK_RequestItem_Positive", "\"Target\" > 0");
                    table.ForeignKey(
                        name: "FK_SponsorshipRequestItems_SponsorshipRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "SponsorshipRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipOpportunities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    TermId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Expectations = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Benefits = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RequestedCash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OfferedCash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AgreedCash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RequestedInKind = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    OfferedInKind = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    AgreedInKind = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    LastContactAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NextContactAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OfferDueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ExpectedCloseAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    LostReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    NeedsReview = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipOpportunities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunities_Committees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "Committees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunities_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunities_CompanyContacts_ContactId_CompanyId",
                        columns: x => new { x.ContactId, x.CompanyId },
                        principalTable: "CompanyContacts",
                        principalColumns: new[] { "Id", "CompanyId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunities_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipAgreements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    AgreedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipAgreements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipAgreements_SponsorshipOpportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "SponsorshipOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipInteractions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Summary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Response = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Decisions = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    NextAction = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    NextContactAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipInteractions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipInteractions_CompanyContacts_ContactId",
                        column: x => x.ContactId,
                        principalTable: "CompanyContacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipInteractions_Members_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipInteractions_SponsorshipOpportunities_Opportunit~",
                        column: x => x.OpportunityId,
                        principalTable: "SponsorshipOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipOpportunityAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipOpportunityAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunityAssignments_Members_UserId",
                        column: x => x.UserId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunityAssignments_SponsorshipOpportunities_~",
                        column: x => x.OpportunityId,
                        principalTable: "SponsorshipOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipOpportunityEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipOpportunityEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunityEvents_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunityEvents_SponsorshipOpportunities_Oppor~",
                        column: x => x.OpportunityId,
                        principalTable: "SponsorshipOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipOpportunityRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipOpportunityRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunityRequests_SponsorshipOpportunities_Opp~",
                        column: x => x.OpportunityId,
                        principalTable: "SponsorshipOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipOpportunityRequests_SponsorshipRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "SponsorshipRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipStatusHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Previous = table.Column<int>(type: "integer", nullable: false),
                    Current = table.Column<int>(type: "integer", nullable: false),
                    Explanation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorshipStatusHistories_Members_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipStatusHistories_SponsorshipOpportunities_Opportu~",
                        column: x => x.OpportunityId,
                        principalTable: "SponsorshipOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorObligations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgreementId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Evidence = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorObligations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SponsorObligations_SponsorshipAgreements_AgreementId",
                        column: x => x.AgreementId,
                        principalTable: "SponsorshipAgreements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorObligations_WorkItems_WorkItemId",
                        column: x => x.WorkItemId,
                        principalTable: "WorkItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipAgreementItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgreementId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Committed = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Unit = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Currency = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ExpectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipAgreementItems", x => x.Id);
                    table.CheckConstraint("CK_AgreementItem_Positive", "\"Committed\" > 0");
                    table.ForeignKey(
                        name: "FK_SponsorshipAgreementItems_SponsorshipAgreements_AgreementId",
                        column: x => x.AgreementId,
                        principalTable: "SponsorshipAgreements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipAgreementAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipAgreementAllocations", x => x.Id);
                    table.CheckConstraint("CK_Allocation_Positive", "\"Value\" > 0");
                    table.ForeignKey(
                        name: "FK_SponsorshipAgreementAllocations_SponsorshipAgreementItems_I~",
                        column: x => x.ItemId,
                        principalTable: "SponsorshipAgreementItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SponsorshipAgreementAllocations_SponsorshipRequestItems_Req~",
                        column: x => x.RequestItemId,
                        principalTable: "SponsorshipRequestItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SponsorshipDeliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SponsorshipDeliveries", x => x.Id);
                    table.CheckConstraint("CK_Delivery_Positive", "\"Value\" > 0");
                    table.ForeignKey(
                        name: "FK_SponsorshipDeliveries_SponsorshipAgreementItems_ItemId",
                        column: x => x.ItemId,
                        principalTable: "SponsorshipAgreementItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkItems_OperationKey",
                table: "WorkItems",
                column: "OperationKey",
                unique: true,
                filter: "\"OperationKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WorkItems_SponsorshipOpportunityId",
                table: "WorkItems",
                column: "SponsorshipOpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkItems_SponsorshipRequestId",
                table: "WorkItems",
                column: "SponsorshipRequestId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Work_SponsorOrigin",
                table: "WorkItems",
                sql: "num_nonnulls(\"SponsorshipRequestId\", \"SponsorshipOpportunityId\") <= 1");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CompanyId",
                table: "Documents",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SponsorObligationId",
                table: "Documents",
                column: "SponsorObligationId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SponsorshipAgreementId",
                table: "Documents",
                column: "SponsorshipAgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SponsorshipDeliveryId",
                table: "Documents",
                column: "SponsorshipDeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SponsorshipInteractionId",
                table: "Documents",
                column: "SponsorshipInteractionId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SponsorshipOpportunityId",
                table: "Documents",
                column: "SponsorshipOpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SponsorshipRequestId",
                table: "Documents",
                column: "SponsorshipRequestId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Document_OneParent",
                table: "Documents",
                sql: "num_nonnulls(\"WorkItemId\", \"CompanyId\", \"SponsorshipRequestId\", \"SponsorshipOpportunityId\", \"SponsorshipAgreementId\", \"SponsorshipInteractionId\", \"SponsorshipDeliveryId\", \"SponsorObligationId\") = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Committees_IsSponsorship",
                table: "Committees",
                column: "IsSponsorship",
                unique: true,
                filter: "\"IsSponsorship\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_ChecklistItems_EventId",
                table: "ChecklistItems",
                column: "EventId",
                unique: true,
                filter: "\"IsSponsorship\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_NormalizedName",
                table: "Companies",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyAssignments_CompanyId_UserId",
                table: "CompanyAssignments",
                columns: new[] { "CompanyId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyAssignments_UserId",
                table: "CompanyAssignments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyContacts_CompanyId",
                table: "CompanyContacts",
                column: "CompanyId",
                unique: true,
                filter: "\"IsPrimary\" = TRUE AND \"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorObligations_AgreementId_OperationKey",
                table: "SponsorObligations",
                columns: new[] { "AgreementId", "OperationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorObligations_WorkItemId",
                table: "SponsorObligations",
                column: "WorkItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipAgreementAllocations_ItemId_RequestItemId",
                table: "SponsorshipAgreementAllocations",
                columns: new[] { "ItemId", "RequestItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipAgreementAllocations_RequestItemId",
                table: "SponsorshipAgreementAllocations",
                column: "RequestItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipAgreementItems_AgreementId",
                table: "SponsorshipAgreementItems",
                column: "AgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipAgreements_OpportunityId",
                table: "SponsorshipAgreements",
                column: "OpportunityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipDeliveries_ItemId_OperationKey",
                table: "SponsorshipDeliveries",
                columns: new[] { "ItemId", "OperationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipInteractions_ActorId",
                table: "SponsorshipInteractions",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipInteractions_ContactId",
                table: "SponsorshipInteractions",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipInteractions_OpportunityId",
                table: "SponsorshipInteractions",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunities_CommitteeId",
                table: "SponsorshipOpportunities",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunities_CompanyId",
                table: "SponsorshipOpportunities",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunities_ContactId_CompanyId",
                table: "SponsorshipOpportunities",
                columns: new[] { "ContactId", "CompanyId" });

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunities_TermId_CommitteeId_Status_NextCont~",
                table: "SponsorshipOpportunities",
                columns: new[] { "TermId", "CommitteeId", "Status", "NextContactAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunityAssignments_OpportunityId_UserId",
                table: "SponsorshipOpportunityAssignments",
                columns: new[] { "OpportunityId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunityAssignments_UserId",
                table: "SponsorshipOpportunityAssignments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunityEvents_EventId",
                table: "SponsorshipOpportunityEvents",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunityEvents_OpportunityId_EventId",
                table: "SponsorshipOpportunityEvents",
                columns: new[] { "OpportunityId", "EventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunityRequests_OpportunityId_RequestId",
                table: "SponsorshipOpportunityRequests",
                columns: new[] { "OpportunityId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipOpportunityRequests_RequestId",
                table: "SponsorshipOpportunityRequests",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequestAssignments_RequestId_UserId",
                table: "SponsorshipRequestAssignments",
                columns: new[] { "RequestId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequestAssignments_UserId",
                table: "SponsorshipRequestAssignments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequestItems_RequestId",
                table: "SponsorshipRequestItems",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequests_CommitteeId",
                table: "SponsorshipRequests",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequests_EventId_OperationKey",
                table: "SponsorshipRequests",
                columns: new[] { "EventId", "OperationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequests_EventId_SourceCommitteeId_TermId",
                table: "SponsorshipRequests",
                columns: new[] { "EventId", "SourceCommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequests_TermId_CommitteeId_Status_DueAt",
                table: "SponsorshipRequests",
                columns: new[] { "TermId", "CommitteeId", "Status", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipStatusHistories_ActorId",
                table: "SponsorshipStatusHistories",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipStatusHistories_OpportunityId",
                table: "SponsorshipStatusHistories",
                column: "OpportunityId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Companies_CompanyId",
                table: "Documents",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_SponsorObligations_SponsorObligationId",
                table: "Documents",
                column: "SponsorObligationId",
                principalTable: "SponsorObligations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_SponsorshipAgreements_SponsorshipAgreementId",
                table: "Documents",
                column: "SponsorshipAgreementId",
                principalTable: "SponsorshipAgreements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_SponsorshipDeliveries_SponsorshipDeliveryId",
                table: "Documents",
                column: "SponsorshipDeliveryId",
                principalTable: "SponsorshipDeliveries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_SponsorshipInteractions_SponsorshipInteractionId",
                table: "Documents",
                column: "SponsorshipInteractionId",
                principalTable: "SponsorshipInteractions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_SponsorshipOpportunities_SponsorshipOpportunityId",
                table: "Documents",
                column: "SponsorshipOpportunityId",
                principalTable: "SponsorshipOpportunities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_SponsorshipRequests_SponsorshipRequestId",
                table: "Documents",
                column: "SponsorshipRequestId",
                principalTable: "SponsorshipRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkItems_SponsorshipOpportunities_SponsorshipOpportunityId",
                table: "WorkItems",
                column: "SponsorshipOpportunityId",
                principalTable: "SponsorshipOpportunities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkItems_SponsorshipRequests_SponsorshipRequestId",
                table: "WorkItems",
                column: "SponsorshipRequestId",
                principalTable: "SponsorshipRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Mark one existing default sponsor checklist row per event, preserving its state.
            migrationBuilder.Sql("""
                UPDATE "ChecklistItems" SET "IsSponsorship" = TRUE
                WHERE "Id" IN (
                    SELECT DISTINCT ON ("EventId") "Id" FROM "ChecklistItems"
                    WHERE "Title" = 'Sponsor bulundu'
                    ORDER BY "EventId", "CreatedAt", "Id"
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Companies_CompanyId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_SponsorObligations_SponsorObligationId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_SponsorshipAgreements_SponsorshipAgreementId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_SponsorshipDeliveries_SponsorshipDeliveryId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_SponsorshipInteractions_SponsorshipInteractionId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_SponsorshipOpportunities_SponsorshipOpportunityId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_SponsorshipRequests_SponsorshipRequestId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkItems_SponsorshipOpportunities_SponsorshipOpportunityId",
                table: "WorkItems");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkItems_SponsorshipRequests_SponsorshipRequestId",
                table: "WorkItems");

            migrationBuilder.DropTable(
                name: "CompanyAssignments");

            migrationBuilder.DropTable(
                name: "SponsorObligations");

            migrationBuilder.DropTable(
                name: "SponsorshipAgreementAllocations");

            migrationBuilder.DropTable(
                name: "SponsorshipDeliveries");

            migrationBuilder.DropTable(
                name: "SponsorshipInteractions");

            migrationBuilder.DropTable(
                name: "SponsorshipOpportunityAssignments");

            migrationBuilder.DropTable(
                name: "SponsorshipOpportunityEvents");

            migrationBuilder.DropTable(
                name: "SponsorshipOpportunityRequests");

            migrationBuilder.DropTable(
                name: "SponsorshipRequestAssignments");

            migrationBuilder.DropTable(
                name: "SponsorshipStatusHistories");

            migrationBuilder.DropTable(
                name: "SponsorshipRequestItems");

            migrationBuilder.DropTable(
                name: "SponsorshipAgreementItems");

            migrationBuilder.DropTable(
                name: "SponsorshipRequests");

            migrationBuilder.DropTable(
                name: "SponsorshipAgreements");

            migrationBuilder.DropTable(
                name: "SponsorshipOpportunities");

            migrationBuilder.DropTable(
                name: "CompanyContacts");

            migrationBuilder.DropTable(
                name: "Companies");

            migrationBuilder.DropIndex(
                name: "IX_WorkItems_OperationKey",
                table: "WorkItems");

            migrationBuilder.DropIndex(
                name: "IX_WorkItems_SponsorshipOpportunityId",
                table: "WorkItems");

            migrationBuilder.DropIndex(
                name: "IX_WorkItems_SponsorshipRequestId",
                table: "WorkItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Work_SponsorOrigin",
                table: "WorkItems");

            migrationBuilder.DropIndex(
                name: "IX_Documents_CompanyId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SponsorObligationId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SponsorshipAgreementId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SponsorshipDeliveryId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SponsorshipInteractionId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SponsorshipOpportunityId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SponsorshipRequestId",
                table: "Documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Document_OneParent",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Committees_IsSponsorship",
                table: "Committees");

            migrationBuilder.DropIndex(
                name: "IX_ChecklistItems_EventId",
                table: "ChecklistItems");

            migrationBuilder.DropColumn(
                name: "OperationKey",
                table: "WorkItems");

            migrationBuilder.DropColumn(
                name: "SponsorshipOpportunityId",
                table: "WorkItems");

            migrationBuilder.DropColumn(
                name: "SponsorshipRequestId",
                table: "WorkItems");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SponsorObligationId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SponsorshipAgreementId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SponsorshipDeliveryId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SponsorshipInteractionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SponsorshipOpportunityId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SponsorshipRequestId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "IsSponsorship",
                table: "Committees");

            migrationBuilder.DropColumn(
                name: "IsSponsorship",
                table: "ChecklistItems");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkItemId",
                table: "Documents",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChecklistItems_EventId",
                table: "ChecklistItems",
                column: "EventId");
        }
    }
}
