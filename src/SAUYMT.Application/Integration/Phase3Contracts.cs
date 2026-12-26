namespace SAUYMT.Application.Integration;

/// <summary>Exactly one typed source; General uses an explicit caller-validated committee and term.</summary>
public sealed record Phase3Source(Guid? EventId=null,Guid? CompetitionId=null,Guid? CompetitionTeamId=null,
    Guid? SponsorshipAgreementId=null,Guid? SponsorObligationId=null,Guid? AnnouncementId=null,
    Guid? GeneralCommitteeId=null,Guid? GeneralTermId=null);
public sealed record Phase3SourceScope(Guid CommitteeId,Guid TermId,string Title);
public interface IPhase3SourceAccess
{
    Task<Phase3SourceScope> RequireAsync(Phase3Source source,bool manage,CancellationToken ct=default);
    Task RequireOpenAsync(Phase3Source source,CancellationToken ct=default);
}
/// <summary>Called inside the module transaction, after its first save and before final commit.</summary>
public interface IPhase3WorkflowHooks
{
    Task ValidateEventChecklistAsync(Guid eventId, SAUYMT.Domain.Events.MediaChecklistKind kind, SAUYMT.Domain.Events.ChecklistStatus status, CancellationToken ct = default);
    Task ValidateWorkCompletionAsync(Guid workItemId, CancellationToken ct = default);
    Task MediaChangedAsync(Guid mediaRequestId,CancellationToken ct=default);
    Task CompetitionChangedAsync(Guid competitionId,Guid? teamId,CancellationToken ct=default);
}
public sealed record Phase3CalendarEntry(string Title,DateTimeOffset Start,DateTimeOffset End,string Url,string Color);
public interface IPhase3CalendarFeed
{
    Task<List<Phase3CalendarEntry>> GetAsync(DateTimeOffset from,DateTimeOffset to,Guid? termId,CancellationToken ct=default);
}
