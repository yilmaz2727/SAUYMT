using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Application.Sponsorship;

public sealed partial class SponsorshipOperations
{
    public async Task SaveObligationEvidenceAsync(Guid id,Guid version,string? evidence,CancellationToken ct=default)
    {
        var entity=await db.SponsorObligations.Include(x=>x.WorkItem).ThenInclude(x=>x.Assignments).SingleAsync(x=>x.Id==id,ct);
        await access.RequireAsync(entity.WorkItem.CommitteeId,entity.WorkItem.TermId,false,ct);
        await WorkReadGuard.RequireAsync(entity.WorkItem,access,ct);await permissions.OpenAsync(entity.WorkItem.TermId,ct);ClubOperations.MatchVersion(entity,version);
        if(!entity.WorkItem.Assignments.Any(x=>x.UserId==access.UserId)&&!await access.CanAccessAsync(entity.WorkItem.CommitteeId,entity.WorkItem.TermId,true,ct))throw new AccessDeniedException();
        if((evidence?.Length??0)>4000)throw new BusinessRuleException("Kanıt notu çok uzun.");
        if(string.IsNullOrWhiteSpace(evidence)&&entity.WorkItem.Status==WorkStatus.Completed&&await ((Media.IMediaDbContext)db).MediaRequests.AnyAsync(x=>x.SponsorObligationId==entity.Id,ct))throw new BusinessRuleException("Tamamlanmış medya yükümlülüğünün kanıtı silinemez; önce görevi yeniden açın.");
        entity.Evidence=Text(evidence);await SaveAsync(ct);
    }
    public async Task<Guid> CreateAgreementAsync(Guid opportunityId,Guid version,string? notes,CancellationToken ct=default)
    {
        var opportunity=await permissions.OpportunityAsync(opportunityId,true,ct);await permissions.RequireScopeAsync(opportunity.CommitteeId,opportunity.TermId,true,ct);
        var existing=await db.SponsorshipAgreements.FirstOrDefaultAsync(x=>x.OpportunityId==opportunityId,ct);if(existing!=null)return existing.Id;
        ClubOperations.MatchVersion(opportunity,version);
        if(opportunity.Status is < OpportunityStatus.Negotiating or >= OpportunityStatus.Won)throw new BusinessRuleException("Önce firma ile görüşme aşamasına geçin.");
        var agreement=new SponsorshipAgreement{OpportunityId=opportunityId,AgreedAt=clock.GetUtcNow(),Notes=Text(notes)};db.SponsorshipAgreements.Add(agreement);opportunity.UpdatedAt=clock.GetUtcNow();
        var boardUsers=await db.BoardUserIdsAsync(ct);
        await NotifyAsync(boardUsers,"Anlaşma onayı bekleniyor: "+opportunity.Title,"/Sponsorship/Agreement/"+agreement.Id,$"agreement-pending:{agreement.Id}",ct);
        await SaveAsync(ct);return agreement.Id;
    }
    public async Task<Guid> AddAgreementItemAsync(AgreementItemInput input,CancellationToken ct=default)
    {
        Validate(input);SponsorshipRules.Positive(input.Committed);var unit=Unit(input.Kind,input.Unit,input.Currency);
        var agreement=await db.SponsorshipAgreements.Include(x=>x.Opportunity).SingleAsync(x=>x.Id==input.AgreementId,ct);
        await permissions.RequireScopeAsync(agreement.Opportunity.CommitteeId,agreement.Opportunity.TermId,true,ct);ClubOperations.MatchVersion(agreement,input.Version);
        if(agreement.Status!=AgreementStatus.PendingApproval)throw new BusinessRuleException("Onaylanan anlaşmanın kalemleri değiştirilemez.");
        if(input.Kind==SupportKind.Cash&&input.Currency!=agreement.Opportunity.Currency)throw new BusinessRuleException("Maddi destek görüşmenin para birimiyle aynı olmalıdır; farklı para birimi için ayrı görüşme açın.");
        var item=new SponsorshipAgreementItem{AgreementId=agreement.Id,Kind=input.Kind,Description=Text(input.Description),Committed=input.Committed,Unit=unit,Currency=input.Currency,ExpectedAt=ClubTime.ToUtc(input.ExpectedAt)};
        db.SponsorshipAgreementItems.Add(item);agreement.UpdatedAt=clock.GetUtcNow();await SaveAsync(ct);return item.Id;
    }
    public async Task AllocateAsync(Guid itemId,Guid version,Guid requestItemId,decimal value,CancellationToken ct=default)
    {
        SponsorshipRules.Positive(value);
        var item=await db.SponsorshipAgreementItems.Include(x=>x.Agreement).ThenInclude(x=>x.Opportunity).Include(x=>x.Allocations).SingleAsync(x=>x.Id==itemId,ct);
        var opportunity=item.Agreement.Opportunity;await permissions.RequireScopeAsync(opportunity.CommitteeId,opportunity.TermId,true,ct);ClubOperations.MatchVersion(item,version);
        if(item.Agreement.Status!=AgreementStatus.PendingApproval)throw new BusinessRuleException("Dağıtım onaydan önce yapılmalıdır.");
        var need=await db.SponsorshipRequestItems.Include(x=>x.Request).SingleAsync(x=>x.Id==requestItemId,ct);
        if(need.Request.TermId!=opportunity.TermId||need.Request.CommitteeId!=opportunity.CommitteeId||need.Request.Status==RequestStatus.Cancelled||!await db.SponsorshipOpportunityRequests.AnyAsync(x=>x.OpportunityId==opportunity.Id&&x.RequestId==need.RequestId,ct))throw new BusinessRuleException("İhtiyaç görüşmenin bağlı taleplerinden olmalıdır.");
        if(need.Kind!=item.Kind||need.Unit!=item.Unit||item.Kind==SupportKind.Cash&&need.Currency!=item.Currency)throw new BusinessRuleException("Destek türü, birim ve para birimi ihtiyaçla eşleşmelidir.");
        var existing=item.Allocations.FirstOrDefault(x=>x.RequestItemId==requestItemId);
        if(item.Allocations.Where(x=>x!=existing).Sum(x=>x.Value)+value>item.Committed)throw new BusinessRuleException("Dağıtım taahhüt edilen toplamı aşamaz.");
        if(existing==null)db.SponsorshipAgreementAllocations.Add(new(){ItemId=item.Id,RequestItemId=requestItemId,Value=value});else existing.Value=value;
        item.UpdatedAt=clock.GetUtcNow();item.Agreement.UpdatedAt=clock.GetUtcNow();await SaveAsync(ct);
    }
    public async Task DecideAgreementAsync(Guid id,Guid version,bool approve,CancellationToken ct=default)
    {
        if(!access.IsBoard)throw new AccessDeniedException();
        var agreement=await db.SponsorshipAgreements.Include(x=>x.Opportunity).ThenInclude(x=>x.Assignments).Include(x=>x.Items).ThenInclude(x=>x.Deliveries).SingleAsync(x=>x.Id==id,ct);
        await permissions.OpenAsync(agreement.Opportunity.TermId,ct);ClubOperations.MatchVersion(agreement,version);
        if(approve&&agreement.Status!=AgreementStatus.PendingApproval||!approve&&agreement.Status==AgreementStatus.Cancelled)throw new BusinessRuleException("Anlaşma durumu bu işleme uygun değil.");
        if(approve&&agreement.Items.Count==0)throw new BusinessRuleException("En az bir destek kalemi ekleyin.");
        if(!approve&&agreement.Items.Any(x=>x.Received>0))throw new BusinessRuleException("Teslim kaydı olan anlaşma iptal edilemez; yönetim incelemesi gerekir.");
        await using var tx=await db.BeginTransactionAsync(ct);
        agreement.Status=approve?AgreementStatus.Approved:AgreementStatus.Cancelled;agreement.ApprovedBy=access.UserId;agreement.ApprovedAt=clock.GetUtcNow();
        var opportunity=agreement.Opportunity;
        if(approve)
        {
            db.SponsorshipStatusHistories.Add(new(){OpportunityId=opportunity.Id,Previous=opportunity.Status,Current=OpportunityStatus.Won,Explanation="Yönetim anlaşmayı onayladı.",ActorId=access.UserId});
            opportunity.Status=OpportunityStatus.Won;opportunity.AgreedCash=agreement.Items.Where(x=>x.Kind==SupportKind.Cash).Sum(x=>x.Committed);
        }
        else {opportunity.NeedsReview=true;opportunity.AgreedCash=0;}
        await NotifyAsync(opportunity.Assignments.Select(x=>x.UserId),approve?"Sponsorluk anlaşması onaylandı":"Anlaşma iptal edildi","/Sponsorship/Agreement/"+id,$"agreement-decision:{id}:{version}",ct);
        await db.SaveChangesAsync(ct);await SyncRequestsAsync(id,ct);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);await PushAsync(ct);
    }
    public async Task<Guid> DeliverAsync(DeliveryInput input,CancellationToken ct=default)
    {
        Validate(input);SponsorshipRules.Positive(input.Value);if(input.OperationKey==Guid.Empty)throw new BusinessRuleException("İşlem anahtarı gereklidir.");
        var item=await db.SponsorshipAgreementItems.Include(x=>x.Agreement).ThenInclude(x=>x.Opportunity).ThenInclude(x=>x.Assignments).Include(x=>x.Deliveries).SingleAsync(x=>x.Id==input.ItemId,ct);
        var agreement=item.Agreement;await permissions.RequireScopeAsync(agreement.Opportunity.CommitteeId,agreement.Opportunity.TermId,true,ct);
        var existing=item.Deliveries.FirstOrDefault(x=>x.OperationKey==input.OperationKey);if(existing!=null)return existing.Id;
        ClubOperations.MatchVersion(item,input.Version);
        if(!SponsorshipRules.IsApproved(agreement.Status))throw new BusinessRuleException("Önce yönetim anlaşmayı onaylamalıdır.");
        if(item.Received+input.Value>item.Committed)throw new BusinessRuleException("Teslim toplamı taahhüdü aşamaz.");
        var deliveredAt=ClubTime.ToUtc(input.DeliveredAt);if(deliveredAt>clock.GetUtcNow().AddMinutes(5))throw new BusinessRuleException("Gelecekte gerçekleşecek teslim kaydedilemez.");
        var delivery=new SponsorshipDelivery{ItemId=item.Id,OperationKey=input.OperationKey,Value=input.Value,DeliveredAt=deliveredAt,Notes=Text(input.Notes)};db.SponsorshipDeliveries.Add(delivery);
        item.UpdatedAt=clock.GetUtcNow();agreement.UpdatedAt=clock.GetUtcNow();
        var lines=await db.SponsorshipAgreementItems.Include(x=>x.Deliveries).Where(x=>x.AgreementId==agreement.Id).ToListAsync(ct);
        agreement.Status=SponsorshipRules.DeliveryStatus(lines.Select(x=>(x.Committed,x.Received)));
        await NotifyAsync(agreement.Opportunity.Assignments.Select(x=>x.UserId),"Destek teslim alındı: "+item.Description,"/Sponsorship/Agreement/"+agreement.Id,$"delivery:{delivery.Id}",ct);
        await SaveAsync(ct);return delivery.Id;
    }
    public async Task<Guid> CreateTaskAsync(SponsorTaskInput input,CancellationToken ct=default)
    {
        Validate(input);if(new[]{input.RequestId,input.OpportunityId,input.AgreementId}.Count(x=>x.HasValue)!=1||input.OperationKey==Guid.Empty)throw new BusinessRuleException("Tek bir kaynak ve işlem anahtarı gereklidir.");
        Guid term,sourceCommittee;Guid? opportunityId=input.OpportunityId;
        if(input.RequestId.HasValue){var request=await permissions.RequestAsync(input.RequestId.Value,true,ct);term=request.TermId;sourceCommittee=request.CommitteeId;}
        else
        {
            if(input.AgreementId.HasValue)opportunityId=await db.SponsorshipAgreements.Where(x=>x.Id==input.AgreementId).Select(x=>x.OpportunityId).SingleAsync(ct);
            var opportunity=await permissions.OpportunityAsync(opportunityId!.Value,true,ct);term=opportunity.TermId;sourceCommittee=opportunity.CommitteeId;await permissions.RequireScopeAsync(sourceCommittee,term,true,ct);
        }
        var existing=await db.WorkItems.FirstOrDefaultAsync(x=>x.OperationKey==input.OperationKey,ct);
        if(existing!=null)
        {
            if(existing.SponsorshipRequestId!=input.RequestId||existing.SponsorshipOpportunityId!=opportunityId)throw new BusinessRuleException("İşlem anahtarı başka bir kaynağa ait.");
            return existing.Id;
        }
        if(!await db.Committees.AnyAsync(x=>x.Id==input.CommitteeId&&x.IsActive,ct))throw new BusinessRuleException("Hedef komite aktif olmalıdır.");
        // Source leader may route an explicit sponsor obligation to a different committee;
        // the destination is validated independently through its active term membership.
        if(!input.AgreementId.HasValue&&input.CommitteeId!=sourceCommittee)throw new AccessDeniedException();
        await permissions.MemberAsync(input.UserId,input.CommitteeId,term,ct);
        var task=new WorkItem{Title=Text(input.Title),Description=Text(input.Description),CommitteeId=input.CommitteeId,TermId=term,SponsorshipRequestId=input.RequestId,SponsorshipOpportunityId=opportunityId,OperationKey=input.OperationKey,DueAt=ClubTime.ToUtc(input.DueAt),Assignments=[new(){UserId=input.UserId}]};
        db.WorkItems.Add(task);
        if(input.AgreementId.HasValue)db.SponsorObligations.Add(new(){AgreementId=input.AgreementId.Value,WorkItem=task,OperationKey=input.OperationKey,Evidence=Text(input.Evidence)});
        await NotifyAsync([input.UserId],"Sponsor görevi: "+task.Title,"/Work/Details/"+task.Id,$"sponsor-task:{input.OperationKey}",ct);
        await SaveAsync(ct);return task.Id;
    }
}
