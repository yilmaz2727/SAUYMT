using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Identity;
using SAUYMT.Domain.Sponsorship;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using SAUYMT.Infrastructure.Authorization;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Media;

namespace SAUYMT.Infrastructure.Persistence;

public sealed class ClubDbContext(DbContextOptions<ClubDbContext> options, IUserContext? actor = null,IOptions<BoardOptions>? boardOptions=null) : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IClubDbContext,ICompetitionDbContext,IMediaDbContext
{
    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<CompetitionCategory> CompetitionCategories => Set<CompetitionCategory>();
    public DbSet<CompetitionEvaluation> CompetitionEvaluations => Set<CompetitionEvaluation>();
    public DbSet<CompetitionStage> CompetitionStages => Set<CompetitionStage>();
    public DbSet<CompetitionTeam> CompetitionTeams => Set<CompetitionTeam>();
    public DbSet<CompetitionTeamMember> CompetitionTeamMembers => Set<CompetitionTeamMember>();
    public DbSet<CompetitionTeamOpening> CompetitionTeamOpenings => Set<CompetitionTeamOpening>();
    public DbSet<CompetitionTeamApplication> CompetitionTeamApplications => Set<CompetitionTeamApplication>();
    public DbSet<CompetitionTeamRegistration> CompetitionTeamRegistrations => Set<CompetitionTeamRegistration>();
    public DbSet<CompetitionTeamStageResult> CompetitionTeamStageResults => Set<CompetitionTeamStageResult>();
    public DbSet<CompetitionChecklistItem> CompetitionChecklistItems => Set<CompetitionChecklistItem>();
    public DbSet<MediaRequest> MediaRequests => Set<MediaRequest>();
    public DbSet<MediaRequestAssignment> MediaRequestAssignments => Set<MediaRequestAssignment>();
    public DbSet<MediaContentVersion> MediaContentVersions => Set<MediaContentVersion>();
    public DbSet<MediaReview> MediaReviews => Set<MediaReview>();
    public DbSet<MediaStatusHistory> MediaStatusHistories => Set<MediaStatusHistory>();
    public DbSet<MediaPublishingPlan> MediaPublishingPlans => Set<MediaPublishingPlan>();
    public DbSet<MediaAlbum> MediaAlbums => Set<MediaAlbum>();
    public DbSet<MediaAlbumItem> MediaAlbumItems => Set<MediaAlbumItem>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyContact> CompanyContacts => Set<CompanyContact>();
    public DbSet<CompanyAssignment> CompanyAssignments => Set<CompanyAssignment>();
    public DbSet<SponsorshipRequest> SponsorshipRequests => Set<SponsorshipRequest>();
    public DbSet<SponsorshipRequestItem> SponsorshipRequestItems => Set<SponsorshipRequestItem>();
    public DbSet<SponsorshipRequestAssignment> SponsorshipRequestAssignments => Set<SponsorshipRequestAssignment>();
    public DbSet<SponsorshipOpportunity> SponsorshipOpportunities => Set<SponsorshipOpportunity>();
    public DbSet<SponsorshipOpportunityAssignment> SponsorshipOpportunityAssignments => Set<SponsorshipOpportunityAssignment>();
    public DbSet<SponsorshipOpportunityEvent> SponsorshipOpportunityEvents => Set<SponsorshipOpportunityEvent>();
    public DbSet<SponsorshipOpportunityRequest> SponsorshipOpportunityRequests => Set<SponsorshipOpportunityRequest>();
    public DbSet<SponsorshipInteraction> SponsorshipInteractions => Set<SponsorshipInteraction>();
    public DbSet<SponsorshipStatusHistory> SponsorshipStatusHistories => Set<SponsorshipStatusHistory>();
    public DbSet<SponsorshipAgreement> SponsorshipAgreements => Set<SponsorshipAgreement>();
    public DbSet<SponsorshipAgreementItem> SponsorshipAgreementItems => Set<SponsorshipAgreementItem>();
    public DbSet<SponsorshipAgreementAllocation> SponsorshipAgreementAllocations => Set<SponsorshipAgreementAllocation>();
    public DbSet<SponsorshipDelivery> SponsorshipDeliveries => Set<SponsorshipDelivery>();
    public DbSet<SponsorObligation> SponsorObligations => Set<SponsorObligation>();
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default) => Database.BeginTransactionAsync(ct);
    public void ClearTracking() => ChangeTracker.Clear();
    public Task<List<Guid>> BoardUserIdsAsync(CancellationToken ct=default)
    {
        var names=(boardOptions?.Value.Roles??[ClubRoles.President,ClubRoles.VicePresident]).Append(ClubRoles.SuperAdmin).ToArray();
        return Users.Where(u=>u.Profile.IsActive&&UserRoles.Any(ur=>ur.UserId==u.Id&&Roles.Any(r=>r.Id==ur.RoleId&&names.Contains(r.Name!)))).Select(u=>u.Id).Distinct().ToListAsync(ct);
    }
    public DbSet<MemberProfile> Members => Set<MemberProfile>();
    public DbSet<AcademicTerm> Terms => Set<AcademicTerm>();
    public DbSet<Committee> Committees => Set<Committee>();
    public DbSet<CommitteeMembership> Memberships => Set<CommitteeMembership>();
    public DbSet<ClubEvent> Events => Set<ClubEvent>();
    public DbSet<EventChecklistItem> ChecklistItems => Set<EventChecklistItem>();
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<WorkItemAssignment> WorkAssignments => Set<WorkItemAssignment>();
    public DbSet<WorkStatusHistory> WorkHistory => Set<WorkStatusHistory>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        SponsorshipMapping.Configure(b);
        CompetitionMapping.Configure(b);
        MediaMapping.Configure(b);
        b.Entity<SponsorshipRequest>().HasOne(x=>x.CompetitionTeam).WithMany().HasForeignKey(x=>new{x.CompetitionTeamId,x.SourceCommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<SponsorshipRequest>().HasIndex(x=>new{x.CompetitionTeamId,x.OperationKey}).IsUnique();
        b.Entity<SponsorshipRequest>().ToTable(t=>t.HasCheckConstraint("CK_SponsorRequest_OneSource","num_nonnulls(\"EventId\",\"CompetitionTeamId\") = 1"));
        b.Entity<Committee>().HasIndex(x=>x.IsCompetition).IsUnique().HasFilter("\"IsCompetition\" = TRUE");
        b.Entity<Committee>().HasIndex(x=>x.IsMedia).IsUnique().HasFilter("\"IsMedia\" = TRUE");
        b.Entity<EventChecklistItem>().HasIndex(x=>new{x.EventId,x.MediaKind}).IsUnique().HasFilter("\"MediaKind\" IS NOT NULL");
        b.Entity<WorkItem>().HasOne(x=>x.Competition).WithMany().HasForeignKey(x=>new{x.CompetitionId,x.CommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<WorkItem>().HasOne(x=>x.CompetitionTeam).WithMany().HasForeignKey(x=>new{x.CompetitionTeamId,x.CommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<MediaRequest>().HasAlternateKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<WorkItem>().HasOne(x=>x.MediaRequest).WithMany().HasForeignKey(x=>new{x.MediaRequestId,x.CommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<WorkItem>().ToTable(t=>t.HasCheckConstraint("CK_Work_TypedOrigin","num_nonnulls(\"EventId\",\"CompetitionId\",\"CompetitionTeamId\",\"MediaRequestId\",\"SponsorshipRequestId\",\"SponsorshipOpportunityId\") <= 1"));
        b.Entity<MediaRequest>().HasOne<Competition>().WithMany().HasForeignKey(x=>new{x.CompetitionId,x.SourceCommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<MediaRequest>().HasOne<CompetitionTeam>().WithMany().HasForeignKey(x=>new{x.CompetitionTeamId,x.SourceCommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<MediaContentVersion>().HasAlternateKey(x=>new{x.Id,x.MediaRequestId});
        b.Entity<MediaRequest>().HasOne<MediaContentVersion>().WithMany().HasForeignKey(x=>new{x.ApprovedVersionId,x.Id}).HasPrincipalKey(x=>new{x.Id,x.MediaRequestId});
        b.Entity<MediaPublishingPlan>().HasOne(x=>x.MediaContentVersion).WithMany().HasForeignKey(x=>new{x.MediaContentVersionId,x.MediaRequestId}).HasPrincipalKey(x=>new{x.Id,x.MediaRequestId});
        b.Entity<Document>().ToTable(t=>t.HasCheckConstraint("CK_Document_OneParent","num_nonnulls(\"WorkItemId\",\"CompanyId\",\"SponsorshipRequestId\",\"SponsorshipOpportunityId\",\"SponsorshipAgreementId\",\"SponsorshipInteractionId\",\"SponsorshipDeliveryId\",\"SponsorObligationId\",\"CompetitionId\",\"CompetitionTeamId\",\"MediaRequestId\",\"MediaContentVersionId\",\"MediaAlbumItemId\") = 1"));
        b.Entity<ApplicationUser>().HasOne(x => x.Profile).WithOne().HasForeignKey<MemberProfile>(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MemberProfile>().Ignore(x => x.FullName);
        b.Entity<MemberProfile>().HasIndex(x => x.StudentNumber).IsUnique();
        b.Entity<AcademicTerm>().HasIndex(x => x.Name).IsUnique();
        b.Entity<AcademicTerm>().HasIndex(x => x.IsActive).IsUnique().HasFilter("\"IsActive\" = TRUE");
        b.Entity<AcademicTerm>().ToTable(t => { t.HasCheckConstraint("CK_Term_Dates", "\"EndsOn\" > \"StartsOn\""); t.HasCheckConstraint("CK_Term_Archive", "NOT (\"IsActive\" AND \"IsArchived\")"); });
        b.Entity<Committee>().HasIndex(x => x.Name).IsUnique();
        b.Entity<CommitteeMembership>().HasIndex(x => new { x.CommitteeId, x.TermId, x.UserId }).IsUnique();
        b.Entity<CommitteeMembership>().HasIndex(x => new { x.UserId, x.TermId });
        b.Entity<ClubEvent>().Ignore(x => x.PreparationPercent);
        b.Entity<ClubEvent>().HasAlternateKey(x => new { x.Id, x.CommitteeId, x.TermId });
        b.Entity<ClubEvent>().HasIndex(x => new { x.TermId, x.CommitteeId, x.StartsAt });
        b.Entity<ClubEvent>().Property(x => x.EstimatedBudget).HasPrecision(14, 2);
        b.Entity<ClubEvent>().ToTable(t => { t.HasCheckConstraint("CK_Event_Dates", "\"EndsAt\" > \"StartsAt\""); t.HasCheckConstraint("CK_Event_Budget", "\"EstimatedBudget\" >= 0"); });
        b.Entity<ClubEvent>().HasOne(x => x.Responsible).WithMany().HasForeignKey(x => x.ResponsibleId);
        b.Entity<EventChecklistItem>().HasOne(x => x.Responsible).WithMany().HasForeignKey(x => x.ResponsibleId);
        b.Entity<WorkItem>().HasOne(x => x.Event).WithMany().HasForeignKey(x => new { x.EventId, x.CommitteeId, x.TermId }).HasPrincipalKey(x => new { x.Id, x.CommitteeId, x.TermId });
        b.Entity<WorkItem>().HasIndex(x => new { x.TermId, x.CommitteeId, x.DueAt });
        b.Entity<WorkItemAssignment>().HasIndex(x => new { x.WorkItemId, x.UserId }).IsUnique();
        b.Entity<WorkItemAssignment>().ToTable("WorkItemAssignment");
        b.Entity<WorkItemAssignment>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        b.Entity<Notification>().HasIndex(x => new { x.UserId, x.DeduplicationKey }).IsUnique();
        b.Entity<Notification>().HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
        b.Entity<Document>().HasIndex(x => x.StorageKey).IsUnique();
        b.Entity<AuditLog>().HasIndex(x => new { x.EntityId, x.OccurredAt });
        foreach (var entityType in b.Model.GetEntityTypes())
        {
            if (typeof(Entity).IsAssignableFrom(entityType.ClrType))
                b.Entity(entityType.ClrType).Property(nameof(Entity.Version)).IsConcurrencyToken();
            foreach (var property in entityType.GetProperties().Where(x => x.ClrType == typeof(string)))
                if (property.GetMaxLength() is null) property.SetMaxLength(property.Name is "Description" or "Body" ? 4000 : 250);
            foreach (var fk in entityType.GetForeignKeys()) fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
        b.Entity<ClubEvent>().Property(x => x.OnlineUrl).HasMaxLength(500);
        // Removing an assignment is safe; operational records themselves are archived.
        b.Entity<WorkItemAssignment>().HasOne(x => x.WorkItem).WithMany(x => x.Assignments).HasForeignKey(x => x.WorkItemId).OnDelete(DeleteBehavior.Cascade);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var changes = ChangeTracker.Entries<Entity>().Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        foreach (var change in changes)
        {
            var now = DateTimeOffset.UtcNow;
            change.Entity.UpdatedAt = now; change.Entity.UpdatedBy = actor?.UserId; change.Entity.Version = Guid.NewGuid();
            if (change.State == EntityState.Added) { change.Entity.CreatedAt = now; change.Entity.CreatedBy = actor?.UserId; }
            if (change.Entity is not Notification)
                AuditLogs.Add(new() { ActorId = actor?.UserId, EntityId = change.Entity.Id, EntityType = change.Entity.GetType().Name, Action = change.State.ToString(), OccurredAt = now });
        }
        // Audit entries contain identifiers and actions only, never property values or secrets.
        return base.SaveChangesAsync(cancellationToken);
    }
}
