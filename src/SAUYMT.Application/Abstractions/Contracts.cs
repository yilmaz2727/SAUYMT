using Microsoft.EntityFrameworkCore;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Tasks;
using SAUYMT.Domain.Sponsorship;
using Microsoft.EntityFrameworkCore.Storage;

namespace SAUYMT.Application.Abstractions;

public interface IClubDbContext
{
    DbSet<Company> Companies { get; }
    DbSet<CompanyContact> CompanyContacts { get; }
    DbSet<CompanyAssignment> CompanyAssignments { get; }
    DbSet<SponsorshipRequest> SponsorshipRequests { get; }
    DbSet<SponsorshipRequestItem> SponsorshipRequestItems { get; }
    DbSet<SponsorshipRequestAssignment> SponsorshipRequestAssignments { get; }
    DbSet<SponsorshipOpportunity> SponsorshipOpportunities { get; }
    DbSet<SponsorshipOpportunityAssignment> SponsorshipOpportunityAssignments { get; }
    DbSet<SponsorshipOpportunityEvent> SponsorshipOpportunityEvents { get; }
    DbSet<SponsorshipOpportunityRequest> SponsorshipOpportunityRequests { get; }
    DbSet<SponsorshipInteraction> SponsorshipInteractions { get; }
    DbSet<SponsorshipStatusHistory> SponsorshipStatusHistories { get; }
    DbSet<SponsorshipAgreement> SponsorshipAgreements { get; }
    DbSet<SponsorshipAgreementItem> SponsorshipAgreementItems { get; }
    DbSet<SponsorshipAgreementAllocation> SponsorshipAgreementAllocations { get; }
    DbSet<SponsorshipDelivery> SponsorshipDeliveries { get; }
    DbSet<SponsorObligation> SponsorObligations { get; }
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
    void ClearTracking();
    Task<List<Guid>> BoardUserIdsAsync(CancellationToken ct=default);
    DbSet<MemberProfile> Members { get; }
    DbSet<AcademicTerm> Terms { get; }
    DbSet<Committee> Committees { get; }
    DbSet<CommitteeMembership> Memberships { get; }
    DbSet<ClubEvent> Events { get; }
    DbSet<EventChecklistItem> ChecklistItems { get; }
    DbSet<WorkItem> WorkItems { get; }
    DbSet<WorkItemAssignment> WorkAssignments { get; }
    DbSet<WorkStatusHistory> WorkHistory { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<Announcement> Announcements { get; }
    DbSet<Document> Documents { get; }
    DbSet<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IUserContext
{
    Guid? UserId { get; }
    bool IsInRole(string role);
}

public interface IClubAccess
{
    bool IsBoard { get; }
    bool IsSuperAdmin { get; }
    Guid UserId { get; }
    Task<bool> CanAccessAsync(Guid committeeId, Guid termId, bool manage, CancellationToken ct = default);
    Task RequireAsync(Guid committeeId, Guid termId, bool manage, CancellationToken ct = default);
    IQueryable<ClubEvent> VisibleEvents();
    IQueryable<WorkItem> VisibleWork();
    IQueryable<CommitteeMembership> VisibleMemberships();
}

public interface INotificationPush
{
    Task SendAsync(Guid userId, CancellationToken ct = default);
}

public interface IFileStorage
{
    Task<string> StoreAsync(Stream content, string extension, CancellationToken ct = default);
    Task<Stream> OpenAsync(string key, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
}

public sealed class AccessDeniedException : Exception;
