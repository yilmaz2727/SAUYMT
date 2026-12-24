using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Operations;

namespace SAUYMT.Application.Sponsorship;

public sealed class SponsorDocumentAccess(IClubDbContext db,IClubAccess access,SponsorshipAccess permissions)
{
    public async Task<(string Action,Guid Id)> RequireAsync(Document doc,bool write,CancellationToken ct=default)
    {
        if(new[]{doc.WorkItemId,doc.CompanyId,doc.SponsorshipRequestId,doc.SponsorshipOpportunityId,doc.SponsorshipAgreementId,doc.SponsorshipInteractionId,doc.SponsorshipDeliveryId,doc.SponsorObligationId}.Count(x=>x.HasValue)!=1)throw new BusinessRuleException("Tek bir belge kaynağı seçin.");
        if(doc.WorkItemId is {} workId)
        {
            var task=await db.WorkItems.Include(x=>x.Term).Include(x=>x.Assignments).SingleAsync(x=>x.Id==workId,ct);
            await access.RequireAsync(task.CommitteeId,task.TermId,write,ct);
            if(!write)await WorkReadGuard.RequireAsync(task,access,ct);
            if(write&&(task.IsArchived||task.Term.IsArchived))throw new BusinessRuleException("Arşivlenmiş kayıtlara belge eklenemez.");
            return("Work",workId);
        }
        if(doc.CompanyId is {} company)
        {await permissions.RequireAreaAsync(write,ct);if(!await db.Companies.AnyAsync(x=>x.Id==company&&(!write||x.IsActive),ct))throw new AccessDeniedException();return("Company",company);}
        if(doc.SponsorshipRequestId is {} requestId)
        {
            var request=await permissions.RequestAsync(requestId,false,ct);
            if(write){await permissions.OpenAsync(request.TermId,ct);if(!await access.CanAccessAsync(request.SourceCommitteeId,request.TermId,true,ct)&&!await access.CanAccessAsync(request.CommitteeId,request.TermId,true,ct))throw new AccessDeniedException();}
            return("Request",requestId);
        }
        if(doc.SponsorObligationId is {} obligationId)
        {
            var obligation=await db.SponsorObligations.Include(x=>x.WorkItem).ThenInclude(x=>x.Assignments).SingleAsync(x=>x.Id==obligationId,ct);
            await access.RequireAsync(obligation.WorkItem.CommitteeId,obligation.WorkItem.TermId,write,ct);await WorkReadGuard.RequireAsync(obligation.WorkItem,access,ct);
            if(write)await permissions.OpenAsync(obligation.WorkItem.TermId,ct);return("Obligations",obligationId);
        }
        var opportunityId=doc.SponsorshipOpportunityId;
        if(doc.SponsorshipInteractionId.HasValue)opportunityId=await db.SponsorshipInteractions.Where(x=>x.Id==doc.SponsorshipInteractionId).Select(x=>x.OpportunityId).SingleAsync(ct);
        var agreementId=doc.SponsorshipAgreementId;
        if(doc.SponsorshipDeliveryId.HasValue)agreementId=await db.SponsorshipDeliveries.Where(x=>x.Id==doc.SponsorshipDeliveryId).Select(x=>x.Item.AgreementId).SingleAsync(ct);
        if(agreementId.HasValue)opportunityId=await db.SponsorshipAgreements.Where(x=>x.Id==agreementId).Select(x=>x.OpportunityId).SingleAsync(ct);
        var opportunity=await permissions.OpportunityAsync(opportunityId!.Value,write,ct);
        return agreementId.HasValue?("Agreement",agreementId.Value):("Opportunity",opportunity.Id);
    }
}
public static class WorkReadGuard
{
    public static async Task RequireAsync(Domain.Tasks.WorkItem task,IClubAccess access,CancellationToken ct)
    {
        if((task.SponsorshipRequestId.HasValue||task.SponsorshipOpportunityId.HasValue)&&!access.IsBoard&&!task.Assignments.Any(x=>x.UserId==access.UserId)&&!await access.CanAccessAsync(task.CommitteeId,task.TermId,true,ct))throw new AccessDeniedException();
    }
}
