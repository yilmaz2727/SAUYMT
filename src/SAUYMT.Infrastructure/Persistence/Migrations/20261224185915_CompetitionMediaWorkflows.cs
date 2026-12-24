using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAUYMT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CompetitionMediaWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Document_OneParent",
                table: "Documents");

            migrationBuilder.AddColumn<Guid>(
                name: "CompetitionId",
                table: "WorkItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompetitionTeamId",
                table: "WorkItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MediaRequestId",
                table: "WorkItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "EventId",
                table: "SponsorshipRequests",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "CompetitionTeamId",
                table: "SponsorshipRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompetitionId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompetitionTeamId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MediaAlbumItemId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MediaContentVersionId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MediaRequestId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCompetition",
                table: "Committees",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsMedia",
                table: "Committees",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MediaKind",
                table: "ChecklistItems",
                type: "integer",
                nullable: true);

            // Preserve existing checklist state; identify at most one legacy default per semantic kind.
            migrationBuilder.Sql("""
                WITH candidates AS (
                    SELECT "Id", CASE "Title" WHEN 'Afiş hazırlandı' THEN 0 WHEN 'Sosyal medya duyurusu yapıldı' THEN 1 ELSE 2 END AS kind,
                           row_number() OVER (PARTITION BY "EventId", "Title" ORDER BY "CreatedAt", "Id") AS ordinal
                    FROM "ChecklistItems" WHERE "Title" IN ('Afiş hazırlandı','Sosyal medya duyurusu yapıldı','Sertifikalar hazırlandı')
                ) UPDATE "ChecklistItems" c SET "MediaKind" = candidates.kind FROM candidates WHERE c."Id" = candidates."Id" AND candidates.ordinal = 1;
                """);

            migrationBuilder.CreateTable(
                name: "CompetitionCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MediaAlbums",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaAlbums", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaAlbums_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Competitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TermId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Organizer = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    OfficialUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ApplicationUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SpecificationUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ApplicationOpensAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApplicationDeadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResultAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Country = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    City = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Mode = table.Column<int>(type: "integer", nullable: false),
                    MinimumTeamSize = table.Column<int>(type: "integer", nullable: false),
                    MaximumTeamSize = table.Column<int>(type: "integer", nullable: false),
                    AllowMultipleTeamsPerMember = table.Column<bool>(type: "boolean", nullable: false),
                    ParticipationConditions = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ApplicationFee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Rewards = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RequiredSkills = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    SuggestedTechnologies = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ResearchOwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResearchNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    LastVerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competitions", x => x.Id);
                    table.UniqueConstraint("AK_Competitions_Id_CommitteeId_TermId", x => new { x.Id, x.CommitteeId, x.TermId });
                    table.CheckConstraint("CK_Competition_Dates", "(\"ApplicationOpensAt\" IS NULL OR \"ApplicationDeadline\" IS NULL OR \"ApplicationDeadline\" >= \"ApplicationOpensAt\") AND (\"StartsAt\" IS NULL OR \"EndsAt\" IS NULL OR \"EndsAt\" >= \"StartsAt\") AND (\"ResultAt\" IS NULL OR \"EndsAt\" IS NULL OR \"ResultAt\" >= \"EndsAt\")");
                    table.CheckConstraint("CK_Competition_Fee", "\"ApplicationFee\" >= 0 AND \"Currency\" IN ('TRY','USD','EUR','GBP')");
                    table.CheckConstraint("CK_Competition_TeamSize", "\"MinimumTeamSize\" >= 1 AND \"MaximumTeamSize\" >= \"MinimumTeamSize\" AND \"MaximumTeamSize\" <= 100");
                    table.ForeignKey(
                        name: "FK_Competitions_Committees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "Committees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Competitions_CompetitionCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "CompetitionCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Competitions_Members_ResearchOwnerId",
                        column: x => x.ResearchOwnerId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Competitions_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaAlbumItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AlbumId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    CapturedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UploadedById = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicationEligibility = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaAlbumItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaAlbumItems_MediaAlbums_AlbumId",
                        column: x => x.AlbumId,
                        principalTable: "MediaAlbums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaAlbumItems_Members_UploadedById",
                        column: x => x.UploadedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompetitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpertiseFit = table.Column<int>(type: "integer", nullable: false),
                    TeamFeasibility = table.Column<int>(type: "integer", nullable: false),
                    PreparationTime = table.Column<int>(type: "integer", nullable: false),
                    CostScore = table.Column<int>(type: "integer", nullable: false),
                    TechnicalFit = table.Column<int>(type: "integer", nullable: false),
                    AcademicValue = table.Column<int>(type: "integer", nullable: false),
                    CareerValue = table.Column<int>(type: "integer", nullable: false),
                    AwardPotential = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Decision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionEvaluations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionEvaluations_Competitions_CompetitionId",
                        column: x => x.CompetitionId,
                        principalTable: "Competitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionEvaluations_Members_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionStages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompetitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Deadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionStages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionStages_Competitions_CompetitionId",
                        column: x => x.CompetitionId,
                        principalTable: "Competitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompetitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TermId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    CaptainId = table.Column<Guid>(type: "uuid", nullable: false),
                    Mentor = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    ProjectName = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    ProjectDescription = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Technologies = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RepositoryUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DocumentationUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CommunicationUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EstimatedBudget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    EquipmentNeeds = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    SponsorshipNeeds = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    PreparationNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeams", x => x.Id);
                    table.UniqueConstraint("AK_CompetitionTeams_Id_CommitteeId_TermId", x => new { x.Id, x.CommitteeId, x.TermId });
                    table.UniqueConstraint("AK_CompetitionTeams_Id_CompetitionId", x => new { x.Id, x.CompetitionId });
                    table.CheckConstraint("CK_CompetitionTeam_Budget", "\"EstimatedBudget\" >= 0 AND \"Currency\" IN ('TRY','USD','EUR','GBP')");
                    table.ForeignKey(
                        name: "FK_CompetitionTeams_Competitions_CompetitionId_CommitteeId_Ter~",
                        columns: x => new { x.CompetitionId, x.CommitteeId, x.TermId },
                        principalTable: "Competitions",
                        principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeams_Members_CaptainId",
                        column: x => x.CaptainId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionChecklistItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ResponsibleId = table.Column<Guid>(type: "uuid", nullable: true),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionChecklistItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionChecklistItems_CompetitionTeams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "CompetitionTeams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionChecklistItems_Members_ResponsibleId",
                        column: x => x.ResponsibleId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeamMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeamMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamMembers_CompetitionTeams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "CompetitionTeams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamMembers_Members_UserId",
                        column: x => x.UserId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeamOpenings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Skills = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Seats = table.Column<int>(type: "integer", nullable: false),
                    Deadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeamOpenings", x => x.Id);
                    table.CheckConstraint("CK_CompetitionOpening_Seats", "\"Seats\" >= 1 AND \"Seats\" <= 100");
                    table.ForeignKey(
                        name: "FK_CompetitionTeamOpenings_CompetitionTeams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "CompetitionTeams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeamRegistrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResultAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EvaluationNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Achievement = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Award = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ResultVerified = table.Column<bool>(type: "boolean", nullable: false),
                    VerifiedById = table.Column<Guid>(type: "uuid", nullable: true),
                    VerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeamRegistrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamRegistrations_CompetitionTeams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "CompetitionTeams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamRegistrations_Members_VerifiedById",
                        column: x => x.VerifiedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeamStageResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Result = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    IsVerified = table.Column<bool>(type: "boolean", nullable: false),
                    ResultAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RecordedById = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeamStageResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamStageResults_CompetitionStages_StageId",
                        column: x => x.StageId,
                        principalTable: "CompetitionStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamStageResults_CompetitionTeams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "CompetitionTeams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamStageResults_Members_RecordedById",
                        column: x => x.RecordedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionTeamApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Motivation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Experience = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    PortfolioUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ReviewedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionTeamApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamApplications_CompetitionTeamOpenings_Opening~",
                        column: x => x.OpeningId,
                        principalTable: "CompetitionTeamOpenings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamApplications_Members_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompetitionTeamApplications_Members_UserId",
                        column: x => x.UserId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaContentVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    UploadedById = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RevisionNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ReviewStatus = table.Column<int>(type: "integer", nullable: false),
                    ReviewedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaContentVersions", x => x.Id);
                    table.UniqueConstraint("AK_MediaContentVersions_Id_MediaRequestId", x => new { x.Id, x.MediaRequestId });
                    table.CheckConstraint("CK_MediaVersion_Number", "\"Number\" > 0");
                    table.ForeignKey(
                        name: "FK_MediaContentVersions_Members_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaContentVersions_Members_UploadedById",
                        column: x => x.UploadedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceCommitteeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TermId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedById = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompetitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompetitionTeamId = table.Column<Guid>(type: "uuid", nullable: true),
                    SponsorshipAgreementId = table.Column<Guid>(type: "uuid", nullable: true),
                    SponsorObligationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AnnouncementId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ContentType = table.Column<int>(type: "integer", nullable: false),
                    Format = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RequiredInformation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    References = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    LogoRequirements = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Audience = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewDueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DesiredPublishAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Stage = table.Column<int>(type: "integer", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    RequiresBoardApproval = table.Column<bool>(type: "boolean", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    OperationKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprovedVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaRequests", x => x.Id);
                    table.UniqueConstraint("AK_MediaRequests_Id_CommitteeId_TermId", x => new { x.Id, x.CommitteeId, x.TermId });
                    table.CheckConstraint("CK_MediaRequest_OneSource", "num_nonnulls(\"EventId\",\"CompetitionId\",\"CompetitionTeamId\",\"SponsorshipAgreementId\",\"SponsorObligationId\",\"AnnouncementId\") <= 1");
                    table.ForeignKey(
                        name: "FK_MediaRequests_Announcements_AnnouncementId",
                        column: x => x.AnnouncementId,
                        principalTable: "Announcements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_Committees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "Committees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_Committees_SourceCommitteeId",
                        column: x => x.SourceCommitteeId,
                        principalTable: "Committees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_CompetitionTeams_CompetitionTeamId_SourceComm~",
                        columns: x => new { x.CompetitionTeamId, x.SourceCommitteeId, x.TermId },
                        principalTable: "CompetitionTeams",
                        principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_Competitions_CompetitionId_SourceCommitteeId_~",
                        columns: x => new { x.CompetitionId, x.SourceCommitteeId, x.TermId },
                        principalTable: "Competitions",
                        principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_Events_EventId_SourceCommitteeId_TermId",
                        columns: x => new { x.EventId, x.SourceCommitteeId, x.TermId },
                        principalTable: "Events",
                        principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_MediaContentVersions_ApprovedVersionId",
                        column: x => x.ApprovedVersionId,
                        principalTable: "MediaContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_MediaContentVersions_ApprovedVersionId_Id",
                        columns: x => new { x.ApprovedVersionId, x.Id },
                        principalTable: "MediaContentVersions",
                        principalColumns: new[] { "Id", "MediaRequestId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_Members_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_SponsorObligations_SponsorObligationId",
                        column: x => x.SponsorObligationId,
                        principalTable: "SponsorObligations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_SponsorshipAgreements_SponsorshipAgreementId",
                        column: x => x.SponsorshipAgreementId,
                        principalTable: "SponsorshipAgreements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequests_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaContentVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaReviews_MediaContentVersions_MediaContentVersionId",
                        column: x => x.MediaContentVersionId,
                        principalTable: "MediaContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaReviews_Members_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaPublishingPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaContentVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Platform = table.Column<int>(type: "integer", nullable: false),
                    PlannedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Hashtags = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ResponsibleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublishedUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OperationKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaPublishingPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaPublishingPlans_MediaContentVersions_MediaContentVersi~",
                        columns: x => new { x.MediaContentVersionId, x.MediaRequestId },
                        principalTable: "MediaContentVersions",
                        principalColumns: new[] { "Id", "MediaRequestId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaPublishingPlans_MediaRequests_MediaRequestId",
                        column: x => x.MediaRequestId,
                        principalTable: "MediaRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaPublishingPlans_Members_ResponsibleId",
                        column: x => x.ResponsibleId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaRequestAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaRequestAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaRequestAssignments_MediaRequests_MediaRequestId",
                        column: x => x.MediaRequestId,
                        principalTable: "MediaRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaRequestAssignments_Members_UserId",
                        column: x => x.UserId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MediaStatusHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    From = table.Column<int>(type: "integer", nullable: false),
                    To = table.Column<int>(type: "integer", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaStatusHistories_MediaRequests_MediaRequestId",
                        column: x => x.MediaRequestId,
                        principalTable: "MediaRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MediaStatusHistories_Members_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkItems_CompetitionId_CommitteeId_TermId",
                table: "WorkItems",
                columns: new[] { "CompetitionId", "CommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkItems_CompetitionTeamId_CommitteeId_TermId",
                table: "WorkItems",
                columns: new[] { "CompetitionTeamId", "CommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkItems_MediaRequestId_CommitteeId_TermId",
                table: "WorkItems",
                columns: new[] { "MediaRequestId", "CommitteeId", "TermId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Work_TypedOrigin",
                table: "WorkItems",
                sql: "num_nonnulls(\"EventId\",\"CompetitionId\",\"CompetitionTeamId\",\"MediaRequestId\",\"SponsorshipRequestId\",\"SponsorshipOpportunityId\") <= 1");

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequests_CompetitionTeamId_OperationKey",
                table: "SponsorshipRequests",
                columns: new[] { "CompetitionTeamId", "OperationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SponsorshipRequests_CompetitionTeamId_SourceCommitteeId_Ter~",
                table: "SponsorshipRequests",
                columns: new[] { "CompetitionTeamId", "SourceCommitteeId", "TermId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SponsorRequest_OneSource",
                table: "SponsorshipRequests",
                sql: "num_nonnulls(\"EventId\",\"CompetitionTeamId\") = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CompetitionId",
                table: "Documents",
                column: "CompetitionId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CompetitionTeamId",
                table: "Documents",
                column: "CompetitionTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_MediaAlbumItemId",
                table: "Documents",
                column: "MediaAlbumItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_MediaContentVersionId",
                table: "Documents",
                column: "MediaContentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_MediaRequestId",
                table: "Documents",
                column: "MediaRequestId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Document_OneParent",
                table: "Documents",
                sql: "num_nonnulls(\"WorkItemId\",\"CompanyId\",\"SponsorshipRequestId\",\"SponsorshipOpportunityId\",\"SponsorshipAgreementId\",\"SponsorshipInteractionId\",\"SponsorshipDeliveryId\",\"SponsorObligationId\",\"CompetitionId\",\"CompetitionTeamId\",\"MediaRequestId\",\"MediaContentVersionId\",\"MediaAlbumItemId\") = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Committees_IsCompetition",
                table: "Committees",
                column: "IsCompetition",
                unique: true,
                filter: "\"IsCompetition\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_Committees_IsMedia",
                table: "Committees",
                column: "IsMedia",
                unique: true,
                filter: "\"IsMedia\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_ChecklistItems_EventId_MediaKind",
                table: "ChecklistItems",
                columns: new[] { "EventId", "MediaKind" },
                unique: true,
                filter: "\"MediaKind\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionCategories_NormalizedName",
                table: "CompetitionCategories",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionChecklistItems_ResponsibleId",
                table: "CompetitionChecklistItems",
                column: "ResponsibleId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionChecklistItems_TeamId",
                table: "CompetitionChecklistItems",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionEvaluations_CompetitionId",
                table: "CompetitionEvaluations",
                column: "CompetitionId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionEvaluations_ReviewerId",
                table: "CompetitionEvaluations",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_CategoryId",
                table: "Competitions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_CommitteeId",
                table: "Competitions",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_ResearchOwnerId",
                table: "Competitions",
                column: "ResearchOwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_TermId_CommitteeId_Status_ApplicationDeadline",
                table: "Competitions",
                columns: new[] { "TermId", "CommitteeId", "Status", "ApplicationDeadline" });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionStages_CompetitionId_Order",
                table: "CompetitionStages",
                columns: new[] { "CompetitionId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamApplications_OpeningId_UserId",
                table: "CompetitionTeamApplications",
                columns: new[] { "OpeningId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamApplications_ReviewedById",
                table: "CompetitionTeamApplications",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamApplications_UserId",
                table: "CompetitionTeamApplications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamMembers_TeamId_UserId",
                table: "CompetitionTeamMembers",
                columns: new[] { "TeamId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamMembers_UserId",
                table: "CompetitionTeamMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamOpenings_Status_Deadline",
                table: "CompetitionTeamOpenings",
                columns: new[] { "Status", "Deadline" });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamOpenings_TeamId",
                table: "CompetitionTeamOpenings",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamRegistrations_TeamId",
                table: "CompetitionTeamRegistrations",
                column: "TeamId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamRegistrations_VerifiedById",
                table: "CompetitionTeamRegistrations",
                column: "VerifiedById");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeams_CaptainId",
                table: "CompetitionTeams",
                column: "CaptainId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeams_CompetitionId_CommitteeId_TermId",
                table: "CompetitionTeams",
                columns: new[] { "CompetitionId", "CommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamStageResults_RecordedById",
                table: "CompetitionTeamStageResults",
                column: "RecordedById");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamStageResults_StageId",
                table: "CompetitionTeamStageResults",
                column: "StageId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionTeamStageResults_TeamId_StageId",
                table: "CompetitionTeamStageResults",
                columns: new[] { "TeamId", "StageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaAlbumItems_AlbumId",
                table: "MediaAlbumItems",
                column: "AlbumId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaAlbumItems_UploadedById",
                table: "MediaAlbumItems",
                column: "UploadedById");

            migrationBuilder.CreateIndex(
                name: "IX_MediaAlbums_EventId",
                table: "MediaAlbums",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaContentVersions_MediaRequestId_Number",
                table: "MediaContentVersions",
                columns: new[] { "MediaRequestId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaContentVersions_ReviewedById",
                table: "MediaContentVersions",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_MediaContentVersions_UploadedById",
                table: "MediaContentVersions",
                column: "UploadedById");

            migrationBuilder.CreateIndex(
                name: "IX_MediaPublishingPlans_MediaContentVersionId_MediaRequestId",
                table: "MediaPublishingPlans",
                columns: new[] { "MediaContentVersionId", "MediaRequestId" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaPublishingPlans_MediaRequestId",
                table: "MediaPublishingPlans",
                column: "MediaRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaPublishingPlans_OperationKey",
                table: "MediaPublishingPlans",
                column: "OperationKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaPublishingPlans_ResponsibleId",
                table: "MediaPublishingPlans",
                column: "ResponsibleId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaPublishingPlans_Status_PlannedAt",
                table: "MediaPublishingPlans",
                columns: new[] { "Status", "PlannedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequestAssignments_MediaRequestId_UserId",
                table: "MediaRequestAssignments",
                columns: new[] { "MediaRequestId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequestAssignments_UserId",
                table: "MediaRequestAssignments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_AnnouncementId",
                table: "MediaRequests",
                column: "AnnouncementId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_ApprovedVersionId_Id",
                table: "MediaRequests",
                columns: new[] { "ApprovedVersionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_CommitteeId",
                table: "MediaRequests",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_CompetitionId_SourceCommitteeId_TermId",
                table: "MediaRequests",
                columns: new[] { "CompetitionId", "SourceCommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_CompetitionTeamId_SourceCommitteeId_TermId",
                table: "MediaRequests",
                columns: new[] { "CompetitionTeamId", "SourceCommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_EventId_SourceCommitteeId_TermId",
                table: "MediaRequests",
                columns: new[] { "EventId", "SourceCommitteeId", "TermId" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_OperationKey",
                table: "MediaRequests",
                column: "OperationKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_RequestedById",
                table: "MediaRequests",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_SourceCommitteeId",
                table: "MediaRequests",
                column: "SourceCommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_SponsorObligationId",
                table: "MediaRequests",
                column: "SponsorObligationId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_SponsorshipAgreementId",
                table: "MediaRequests",
                column: "SponsorshipAgreementId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaRequests_TermId_CommitteeId_Stage_DueAt",
                table: "MediaRequests",
                columns: new[] { "TermId", "CommitteeId", "Stage", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MediaReviews_MediaContentVersionId",
                table: "MediaReviews",
                column: "MediaContentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaReviews_ReviewerId",
                table: "MediaReviews",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaStatusHistories_ActorId",
                table: "MediaStatusHistories",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaStatusHistories_MediaRequestId",
                table: "MediaStatusHistories",
                column: "MediaRequestId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_CompetitionTeams_CompetitionTeamId",
                table: "Documents",
                column: "CompetitionTeamId",
                principalTable: "CompetitionTeams",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Competitions_CompetitionId",
                table: "Documents",
                column: "CompetitionId",
                principalTable: "Competitions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_MediaAlbumItems_MediaAlbumItemId",
                table: "Documents",
                column: "MediaAlbumItemId",
                principalTable: "MediaAlbumItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_MediaContentVersions_MediaContentVersionId",
                table: "Documents",
                column: "MediaContentVersionId",
                principalTable: "MediaContentVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_MediaRequests_MediaRequestId",
                table: "Documents",
                column: "MediaRequestId",
                principalTable: "MediaRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SponsorshipRequests_CompetitionTeams_CompetitionTeamId_Sour~",
                table: "SponsorshipRequests",
                columns: new[] { "CompetitionTeamId", "SourceCommitteeId", "TermId" },
                principalTable: "CompetitionTeams",
                principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkItems_CompetitionTeams_CompetitionTeamId_CommitteeId_Te~",
                table: "WorkItems",
                columns: new[] { "CompetitionTeamId", "CommitteeId", "TermId" },
                principalTable: "CompetitionTeams",
                principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkItems_Competitions_CompetitionId_CommitteeId_TermId",
                table: "WorkItems",
                columns: new[] { "CompetitionId", "CommitteeId", "TermId" },
                principalTable: "Competitions",
                principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkItems_MediaRequests_MediaRequestId_CommitteeId_TermId",
                table: "WorkItems",
                columns: new[] { "MediaRequestId", "CommitteeId", "TermId" },
                principalTable: "MediaRequests",
                principalColumns: new[] { "Id", "CommitteeId", "TermId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MediaContentVersions_MediaRequests_MediaRequestId",
                table: "MediaContentVersions",
                column: "MediaRequestId",
                principalTable: "MediaRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_CompetitionTeams_CompetitionTeamId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Competitions_CompetitionId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_MediaAlbumItems_MediaAlbumItemId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_MediaContentVersions_MediaContentVersionId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_MediaRequests_MediaRequestId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_SponsorshipRequests_CompetitionTeams_CompetitionTeamId_Sour~",
                table: "SponsorshipRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkItems_CompetitionTeams_CompetitionTeamId_CommitteeId_Te~",
                table: "WorkItems");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkItems_Competitions_CompetitionId_CommitteeId_TermId",
                table: "WorkItems");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkItems_MediaRequests_MediaRequestId_CommitteeId_TermId",
                table: "WorkItems");

            migrationBuilder.DropForeignKey(
                name: "FK_MediaRequests_CompetitionTeams_CompetitionTeamId_SourceComm~",
                table: "MediaRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_MediaRequests_Competitions_CompetitionId_SourceCommitteeId_~",
                table: "MediaRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_MediaContentVersions_MediaRequests_MediaRequestId",
                table: "MediaContentVersions");

            migrationBuilder.DropTable(
                name: "CompetitionChecklistItems");

            migrationBuilder.DropTable(
                name: "CompetitionEvaluations");

            migrationBuilder.DropTable(
                name: "CompetitionTeamApplications");

            migrationBuilder.DropTable(
                name: "CompetitionTeamMembers");

            migrationBuilder.DropTable(
                name: "CompetitionTeamRegistrations");

            migrationBuilder.DropTable(
                name: "CompetitionTeamStageResults");

            migrationBuilder.DropTable(
                name: "MediaAlbumItems");

            migrationBuilder.DropTable(
                name: "MediaPublishingPlans");

            migrationBuilder.DropTable(
                name: "MediaRequestAssignments");

            migrationBuilder.DropTable(
                name: "MediaReviews");

            migrationBuilder.DropTable(
                name: "MediaStatusHistories");

            migrationBuilder.DropTable(
                name: "CompetitionTeamOpenings");

            migrationBuilder.DropTable(
                name: "CompetitionStages");

            migrationBuilder.DropTable(
                name: "MediaAlbums");

            migrationBuilder.DropTable(
                name: "CompetitionTeams");

            migrationBuilder.DropTable(
                name: "Competitions");

            migrationBuilder.DropTable(
                name: "CompetitionCategories");

            migrationBuilder.DropTable(
                name: "MediaRequests");

            migrationBuilder.DropTable(
                name: "MediaContentVersions");

            migrationBuilder.DropIndex(
                name: "IX_WorkItems_CompetitionId_CommitteeId_TermId",
                table: "WorkItems");

            migrationBuilder.DropIndex(
                name: "IX_WorkItems_CompetitionTeamId_CommitteeId_TermId",
                table: "WorkItems");

            migrationBuilder.DropIndex(
                name: "IX_WorkItems_MediaRequestId_CommitteeId_TermId",
                table: "WorkItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Work_TypedOrigin",
                table: "WorkItems");

            migrationBuilder.DropIndex(
                name: "IX_SponsorshipRequests_CompetitionTeamId_OperationKey",
                table: "SponsorshipRequests");

            migrationBuilder.DropIndex(
                name: "IX_SponsorshipRequests_CompetitionTeamId_SourceCommitteeId_Ter~",
                table: "SponsorshipRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SponsorRequest_OneSource",
                table: "SponsorshipRequests");

            migrationBuilder.DropIndex(
                name: "IX_Documents_CompetitionId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_CompetitionTeamId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_MediaAlbumItemId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_MediaContentVersionId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_MediaRequestId",
                table: "Documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Document_OneParent",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Committees_IsCompetition",
                table: "Committees");

            migrationBuilder.DropIndex(
                name: "IX_Committees_IsMedia",
                table: "Committees");

            migrationBuilder.DropIndex(
                name: "IX_ChecklistItems_EventId_MediaKind",
                table: "ChecklistItems");

            migrationBuilder.DropColumn(
                name: "CompetitionId",
                table: "WorkItems");

            migrationBuilder.DropColumn(
                name: "CompetitionTeamId",
                table: "WorkItems");

            migrationBuilder.DropColumn(
                name: "MediaRequestId",
                table: "WorkItems");

            migrationBuilder.DropColumn(
                name: "CompetitionTeamId",
                table: "SponsorshipRequests");

            migrationBuilder.DropColumn(
                name: "CompetitionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "CompetitionTeamId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "MediaAlbumItemId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "MediaContentVersionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "MediaRequestId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "IsCompetition",
                table: "Committees");

            migrationBuilder.DropColumn(
                name: "IsMedia",
                table: "Committees");

            migrationBuilder.DropColumn(
                name: "MediaKind",
                table: "ChecklistItems");

            migrationBuilder.AlterColumn<Guid>(
                name: "EventId",
                table: "SponsorshipRequests",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Document_OneParent",
                table: "Documents",
                sql: "num_nonnulls(\"WorkItemId\", \"CompanyId\", \"SponsorshipRequestId\", \"SponsorshipOpportunityId\", \"SponsorshipAgreementId\", \"SponsorshipInteractionId\", \"SponsorshipDeliveryId\", \"SponsorObligationId\") = 1");
        }
    }
}
