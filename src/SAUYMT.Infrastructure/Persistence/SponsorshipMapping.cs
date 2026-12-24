using Microsoft.EntityFrameworkCore;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Infrastructure.Persistence;

internal static class SponsorshipMapping
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<Committee>().HasIndex(x=>x.IsSponsorship).IsUnique().HasFilter("\"IsSponsorship\" = TRUE");
        b.Entity<Domain.Events.EventChecklistItem>().HasIndex(x=>x.EventId).IsUnique().HasFilter("\"IsSponsorship\" = TRUE");
        b.Entity<Company>().HasIndex(x=>x.NormalizedName).IsUnique();
        b.Entity<CompanyAssignment>().HasIndex(x=>new{x.CompanyId,x.UserId}).IsUnique();
        b.Entity<CompanyContact>().HasIndex(x=>x.CompanyId).IsUnique().HasFilter("\"IsPrimary\" = TRUE AND \"IsActive\" = TRUE");
        b.Entity<CompanyContact>().HasAlternateKey(x=>new{x.Id,x.CompanyId});
        b.Entity<SponsorshipRequest>().HasOne(x=>x.Event).WithMany().HasForeignKey(x=>new{x.EventId,x.SourceCommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<SponsorshipRequest>().HasIndex(x=>new{x.EventId,x.OperationKey}).IsUnique();
        b.Entity<SponsorshipRequest>().HasIndex(x=>new{x.TermId,x.CommitteeId,x.Status,x.DueAt});
        b.Entity<SponsorshipRequestAssignment>().HasIndex(x=>new{x.RequestId,x.UserId}).IsUnique();
        b.Entity<SponsorshipOpportunity>().HasOne(x=>x.Contact).WithMany().HasForeignKey(x=>new{x.ContactId,x.CompanyId}).HasPrincipalKey(x=>new{x.Id,x.CompanyId});
        b.Entity<SponsorshipOpportunity>().HasIndex(x=>new{x.TermId,x.CommitteeId,x.Status,x.NextContactAt});
        b.Entity<SponsorshipOpportunityAssignment>().HasIndex(x=>new{x.OpportunityId,x.UserId}).IsUnique();
        b.Entity<SponsorshipOpportunityEvent>().HasIndex(x=>new{x.OpportunityId,x.EventId}).IsUnique();
        b.Entity<SponsorshipOpportunityRequest>().HasIndex(x=>new{x.OpportunityId,x.RequestId}).IsUnique();
        b.Entity<SponsorshipAgreement>().HasIndex(x=>x.OpportunityId).IsUnique();
        b.Entity<SponsorshipAgreementItem>().Ignore(x=>x.Received);
        b.Entity<SponsorshipAgreementAllocation>().HasIndex(x=>new{x.ItemId,x.RequestItemId}).IsUnique();
        b.Entity<SponsorshipDelivery>().HasIndex(x=>new{x.ItemId,x.OperationKey}).IsUnique();
        b.Entity<SponsorObligation>().HasIndex(x=>new{x.AgreementId,x.OperationKey}).IsUnique();
        b.Entity<SponsorObligation>().HasIndex(x=>x.WorkItemId).IsUnique();
        b.Entity<WorkItem>().HasIndex(x=>x.OperationKey).IsUnique().HasFilter("\"OperationKey\" IS NOT NULL");
        b.Entity<WorkItem>().ToTable(t=>t.HasCheckConstraint("CK_Work_SponsorOrigin", "num_nonnulls(\"SponsorshipRequestId\", \"SponsorshipOpportunityId\") <= 1"));
        b.Entity<Document>().ToTable(t=>t.HasCheckConstraint("CK_Document_OneParent", "num_nonnulls(\"WorkItemId\", \"CompanyId\", \"SponsorshipRequestId\", \"SponsorshipOpportunityId\", \"SponsorshipAgreementId\", \"SponsorshipInteractionId\", \"SponsorshipDeliveryId\", \"SponsorObligationId\") = 1"));
        foreach(var type in new[]{typeof(Company),typeof(CompanyContact),typeof(SponsorshipRequest),typeof(SponsorshipOpportunity),typeof(SponsorshipInteraction),typeof(SponsorshipAgreement),typeof(SponsorObligation),typeof(SponsorshipStatusHistory)})
        foreach(var property in b.Entity(type).Metadata.GetProperties().Where(x=>x.ClrType==typeof(string)))
            property.SetMaxLength(property.Name is "Name" or "Title" or "NormalizedName" ? 180 : property.Name.Contains("Url") || property.Name is "Website" or "LinkedIn" ? 500 : 4000);
        foreach(var type in new[]{typeof(SponsorshipRequestItem),typeof(SponsorshipAgreementItem),typeof(SponsorshipAgreementAllocation),typeof(SponsorshipDelivery),typeof(SponsorshipOpportunity)})
        {
            foreach(var p in b.Entity(type).Metadata.GetProperties().Where(x=>x.ClrType==typeof(decimal))) { p.SetPrecision(18);p.SetScale(2); }
        }
        b.Entity<SponsorshipRequestItem>().ToTable(t=>t.HasCheckConstraint("CK_RequestItem_Positive", "\"Target\" > 0"));
        b.Entity<SponsorshipAgreementItem>().ToTable(t=>t.HasCheckConstraint("CK_AgreementItem_Positive", "\"Committed\" > 0"));
        b.Entity<SponsorshipAgreementAllocation>().ToTable(t=>t.HasCheckConstraint("CK_Allocation_Positive", "\"Value\" > 0"));
        b.Entity<SponsorshipDelivery>().ToTable(t=>t.HasCheckConstraint("CK_Delivery_Positive", "\"Value\" > 0"));
    }
}
