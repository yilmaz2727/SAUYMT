using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Domain.Sponsorship;

public enum SupportKind
{
    [Display(Name="Maddi destek")] Cash, [Display(Name="Ürün")] Product, [Display(Name="Hizmet")] Service,
    [Display(Name="Yemek / içecek")] Catering, [Display(Name="Ulaşım")] Transport, [Display(Name="Konaklama")] Accommodation,
    [Display(Name="Eğitim / lisans")] Education, [Display(Name="Ödül")] Prize, [Display(Name="Mekân")] Venue, [Display(Name="Diğer")] Other
}
public enum RequestStatus
{
    [Display(Name="Yeni talep")] New, [Display(Name="İnceleniyor")] Reviewing, [Display(Name="Sorumlu atandı")] Assigned,
    [Display(Name="Firma araştırılıyor")] Researching, [Display(Name="Görüşmeler devam ediyor")] Negotiating,
    [Display(Name="Kısmen karşılandı")] Partial, [Display(Name="Karşılandı")] Fulfilled, [Display(Name="İptal edildi")] Cancelled
}
public enum OpportunityStatus
{
    [Display(Name="Araştırılıyor")] Research, [Display(Name="İletişime geçilecek")] ToContact, [Display(Name="İletişime geçildi")] Contacted,
    [Display(Name="Görüşülüyor")] Negotiating, [Display(Name="Teklif hazırlanıyor")] PreparingOffer, [Display(Name="Teklif gönderildi")] OfferSent,
    [Display(Name="Yanıt bekleniyor")] AwaitingReply, [Display(Name="Anlaşma sağlandı")] Won,
    [Display(Name="Olumsuz sonuçlandı")] Lost, [Display(Name="Görüşme sonlandırıldı")] Closed
}
public enum AgreementStatus
{
    [Display(Name="Onay bekliyor")] PendingApproval, [Display(Name="Onaylandı")] Approved, [Display(Name="Teslim bekleniyor")] AwaitingDelivery,
    [Display(Name="Kısmen teslim edildi")] Partial, [Display(Name="Tamamen teslim edildi")] Delivered, [Display(Name="İptal edildi")] Cancelled
}
public enum ContactMethod
{
    [Display(Name="E-posta")] Email, [Display(Name="Telefon")] Phone, LinkedIn, [Display(Name="Yüz yüze")] InPerson,
    [Display(Name="Çevrim içi toplantı")] Online, WhatsApp, [Display(Name="Diğer")] Other
}
public sealed class Company : Entity
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public string Sector { get; set; } = "";
    public string? Website { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? LinkedIn { get; set; }
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string Description { get; set; } = "";
    public string PotentialSupport { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTimeOffset? LastContactAt { get; set; }
    public bool IsActive { get; set; } = true;
    public List<CompanyContact> Contacts { get; set; } = [];
    public List<CompanyAssignment> Assignments { get; set; } = [];
}
public sealed class CompanyAssignment : Entity
{
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public MemberProfile User { get; set; } = null!;
}
public sealed class CompanyContact : Entity
{
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Department { get; set; } = "";
    public string Position { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? LinkedIn { get; set; }
    public ContactMethod PreferredMethod { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
}
public sealed class SponsorshipRequest : Entity
{
    public Guid? EventId { get; set; }
    public ClubEvent? Event { get; set; }
    public Guid? CompetitionTeamId { get; set; }
    public Competitions.CompetitionTeam? CompetitionTeam { get; set; }
    public Guid SourceCommitteeId { get; set; }
    public Guid TermId { get; set; }
    public Guid CommitteeId { get; set; }
    public Committee Committee { get; set; } = null!;
    public Guid OperationKey { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Benefits { get; set; } = "";
    public DateTimeOffset DueAt { get; set; }
    public Priority Priority { get; set; }
    public bool IsRequired { get; set; } = true;
    public bool NeedsReview { get; set; }
    public RequestStatus Status { get; set; }
    public List<SponsorshipRequestItem> Items { get; set; } = [];
    public List<SponsorshipRequestAssignment> Assignments { get; set; } = [];
}
public sealed class SponsorshipRequestItem : Entity
{
    public Guid RequestId { get; set; }
    public SponsorshipRequest Request { get; set; } = null!;
    public SupportKind Kind { get; set; }
    public string Description { get; set; } = "";
    public decimal Target { get; set; }
    public string Unit { get; set; } = "adet";
    public string Currency { get; set; } = "TRY";
}
public sealed class SponsorshipRequestAssignment : Entity
{
    public Guid RequestId { get; set; }
    public SponsorshipRequest Request { get; set; } = null!;
    public Guid UserId { get; set; }
    public MemberProfile User { get; set; } = null!;
}
public sealed class SponsorshipOpportunity : Entity
{
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid? ContactId { get; set; }
    public CompanyContact? Contact { get; set; }
    public Guid TermId { get; set; }
    public AcademicTerm Term { get; set; } = null!;
    public Guid CommitteeId { get; set; }
    public Committee Committee { get; set; } = null!;
    public string Title { get; set; } = "";
    public SupportKind Kind { get; set; }
    public string Expectations { get; set; } = "";
    public string Benefits { get; set; } = "";
    public decimal RequestedCash { get; set; }
    public decimal OfferedCash { get; set; }
    public decimal AgreedCash { get; set; }
    public string Currency { get; set; } = "TRY";
    public string RequestedInKind { get; set; } = "";
    public string OfferedInKind { get; set; } = "";
    public string AgreedInKind { get; set; } = "";
    public DateTimeOffset? LastContactAt { get; set; }
    public DateTimeOffset? NextContactAt { get; set; }
    public DateTimeOffset? OfferDueAt { get; set; }
    public DateTimeOffset? ExpectedCloseAt { get; set; }
    public Priority Priority { get; set; }
    public string Notes { get; set; } = "";
    public string LostReason { get; set; } = "";
    public bool NeedsReview { get; set; }
    public OpportunityStatus Status { get; set; }
    public List<SponsorshipOpportunityAssignment> Assignments { get; set; } = [];
    public List<SponsorshipOpportunityEvent> Events { get; set; } = [];
    public List<SponsorshipOpportunityRequest> Requests { get; set; } = [];
}
public sealed class SponsorshipOpportunityAssignment : Entity
{
    public Guid OpportunityId { get; set; }
    public SponsorshipOpportunity Opportunity { get; set; } = null!;
    public Guid UserId { get; set; }
    public MemberProfile User { get; set; } = null!;
}
public sealed class SponsorshipOpportunityEvent : Entity
{
    public Guid OpportunityId { get; set; }
    public SponsorshipOpportunity Opportunity { get; set; } = null!;
    public Guid EventId { get; set; }
    public ClubEvent Event { get; set; } = null!;
}
public sealed class SponsorshipOpportunityRequest : Entity
{
    public Guid OpportunityId { get; set; }
    public SponsorshipOpportunity Opportunity { get; set; } = null!;
    public Guid RequestId { get; set; }
    public SponsorshipRequest Request { get; set; } = null!;
}
public sealed class SponsorshipInteraction : Entity
{
    public Guid OpportunityId { get; set; }
    public SponsorshipOpportunity Opportunity { get; set; } = null!;
    public Guid? ContactId { get; set; }
    public CompanyContact? Contact { get; set; }
    public Guid ActorId { get; set; }
    public MemberProfile Actor { get; set; } = null!;
    public ContactMethod Method { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Summary { get; set; } = "";
    public string Response { get; set; } = "";
    public string Decisions { get; set; } = "";
    public string NextAction { get; set; } = "";
    public DateTimeOffset? NextContactAt { get; set; }
}
public sealed class SponsorshipStatusHistory : Entity
{
    public Guid ActorId {get;set;}
    public MemberProfile Actor {get;set;}=null!;
    public Guid OpportunityId { get; set; }
    public SponsorshipOpportunity Opportunity { get; set; } = null!;
    public OpportunityStatus Previous { get; set; }
    public OpportunityStatus Current { get; set; }
    public string Explanation { get; set; } = "";
}
public sealed class SponsorshipAgreement : Entity
{
    public Guid OpportunityId { get; set; }
    public SponsorshipOpportunity Opportunity { get; set; } = null!;
    public DateTimeOffset AgreedAt { get; set; }
    public AgreementStatus Status { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string Notes { get; set; } = "";
    public List<SponsorshipAgreementItem> Items { get; set; } = [];
}
public sealed class SponsorshipAgreementItem : Entity
{
    public Guid AgreementId { get; set; }
    public SponsorshipAgreement Agreement { get; set; } = null!;
    public SupportKind Kind { get; set; }
    public string Description { get; set; } = "";
    public decimal Committed { get; set; }
    public string Unit { get; set; } = "adet";
    public string Currency { get; set; } = "TRY";
    public DateTimeOffset ExpectedAt { get; set; }
    public List<SponsorshipAgreementAllocation> Allocations { get; set; } = [];
    public List<SponsorshipDelivery> Deliveries { get; set; } = [];
    public decimal Received => Deliveries.Sum(x => x.Value);
}
public sealed class SponsorshipAgreementAllocation : Entity
{
    public Guid ItemId { get; set; }
    public SponsorshipAgreementItem Item { get; set; } = null!;
    public Guid RequestItemId { get; set; }
    public SponsorshipRequestItem RequestItem { get; set; } = null!;
    public decimal Value { get; set; }
}
public sealed class SponsorshipDelivery : Entity
{
    public Guid ItemId { get; set; }
    public SponsorshipAgreementItem Item { get; set; } = null!;
    public Guid OperationKey { get; set; }
    public decimal Value { get; set; }
    public DateTimeOffset DeliveredAt { get; set; }
    public string Notes { get; set; } = "";
}
public sealed class SponsorObligation : Entity
{
    public Guid AgreementId { get; set; }
    public SponsorshipAgreement Agreement { get; set; } = null!;
    public Guid WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;
    public Guid OperationKey { get; set; }
    public string Evidence { get; set; } = "";
}
