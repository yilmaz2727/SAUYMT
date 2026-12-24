using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Infrastructure.Notifications;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.IntegrationTests;

[Collection("postgres")]
public sealed class SponsorshipTests(ClubFixture fixture)
{
    private IClubAccess Access(ClubDbContext db,Guid user)=>fixture.Access(db,user,user==fixture.Admin?ClubRoles.SuperAdmin:ClubRoles.Member);
    private SponsorshipOperations Ops(ClubDbContext db,Guid? user=null){var access=Access(db,user??fixture.SponsorLeader);return new(db,access,new(db,access),TimeProvider.System,new NoPush());}
    private async Task<(Guid Event,Guid Request)> Need(ClubDbContext db,SupportKind kind=SupportKind.Cash,decimal target=5000,string currency="TRY",Guid? eventId=null)
    {
        var id=eventId??await fixture.Operations(db).SaveEventAsync(fixture.EventInput());
        var request=await Ops(db,fixture.Leader).SaveRequestAsync(new(){EventId=id,Title="Need "+Guid.NewGuid(),Kind=kind,Target=target,Currency=currency,Unit=kind==SupportKind.Cash?currency:"kişi"});return(id,request);
    }
    private async Task<Guid> Negotiation(ClubDbContext db,Guid requestId,string currency="TRY")
    {
        var company=await Ops(db).SaveCompanyAsync(new(){Name="Fictional "+Guid.NewGuid(),Email="contact@example.test",UserIds=[fixture.SponsorMember]});
        var request=await db.SponsorshipRequests.SingleAsync(x=>x.Id==requestId);
        var id=await Ops(db).SaveOpportunityAsync(new(){CompanyId=company,TermId=request.TermId,Title="Sponsor conversation",Currency=currency,RequestIds=[requestId],UserIds=[fixture.SponsorMember],NextContactAt=ClubTime.Local(DateTimeOffset.UtcNow.AddHours(1))});
        var op=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==id);
        foreach(var status in new[]{OpportunityStatus.ToContact,OpportunityStatus.Contacted,OpportunityStatus.Negotiating})await Ops(db,fixture.SponsorMember).ChangeOpportunityStatusAsync(id,op.Version,status,"Test contact");
        return id;
    }
    private async Task<(Guid Agreement,Guid Item)> Agreement(ClubDbContext db,Guid requestId,SupportKind kind,decimal committed,string currency="TRY",decimal? allocation=null)
    {
        var opId=await Negotiation(db,requestId,currency);var op=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==opId);
        var agreementId=await Ops(db).CreateAgreementAsync(opId,op.Version,"Test agreement");var agreement=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==agreementId);
        var itemId=await Ops(db).AddAgreementItemAsync(new(){AgreementId=agreementId,Version=agreement.Version,Kind=kind,Description="Promised support",Committed=committed,Unit=kind==SupportKind.Cash?currency:"kişi",Currency=currency,ExpectedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddHours(2))});
        var item=await db.SponsorshipAgreementItems.SingleAsync(x=>x.Id==itemId);var need=await db.SponsorshipRequestItems.FirstAsync(x=>x.RequestId==requestId);
        await Ops(db).AllocateAsync(itemId,item.Version,need.Id,allocation??committed);return(agreementId,itemId);
    }
    private async Task Approve(ClubDbContext db,Guid id){var agreement=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==id);await Ops(db,fixture.Admin).DecideAgreementAsync(id,agreement.Version,true);}

    [Fact]public async Task Company_and_multiple_contacts_can_be_edited_and_archived_without_losing_history()
    {
        await using var db=fixture.OpenDb();var input=new CompanyInput{Name="Unique test "+Guid.NewGuid(),Sector="Software",Notes="private notes"};var id=await Ops(db).SaveCompanyAsync(input);
        var first=await Ops(db).SaveContactAsync(new(){CompanyId=id,Name="Contact A",Email="a@example.test",IsPrimary=true});
        await Ops(db).SaveContactAsync(new(){CompanyId=id,Name="Contact B",Phone="+905551112233"});
        Assert.Equal(2,await db.CompanyContacts.CountAsync(x=>x.CompanyId==id));
        var company=await db.Companies.SingleAsync(x=>x.Id==id);input.Id=id;input.Version=company.Version;input.Name+=" Updated";input.IsActive=false;await Ops(db).SaveCompanyAsync(input);
        Assert.False(company.IsActive);Assert.True(await db.CompanyContacts.AnyAsync(x=>x.Id==first));
    }
    [Fact]public async Task Normalized_duplicate_company_names_are_rejected()
    {
        await using var db=fixture.OpenDb();var name="Example "+Guid.NewGuid();await Ops(db).SaveCompanyAsync(new(){Name=name});
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).SaveCompanyAsync(new(){Name="  "+name.ToUpper()+"  "}));
    }
    [Fact]public async Task Request_replay_is_idempotent_but_distinct_needs_are_supported()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());
        var input=new RequestInput{EventId=e,Title="Cash",Target=5000};var source=Ops(db,fixture.Leader);
        var id=await source.SaveRequestAsync(input);Assert.Equal(id,await source.SaveRequestAsync(input));
        await source.SaveRequestAsync(new(){EventId=e,Title="Catering",Kind=SupportKind.Catering,Target=100,Unit="kişi"});
        Assert.Equal(2,await db.SponsorshipRequests.CountAsync(x=>x.EventId==e));
        Assert.Equal(1,await db.Notifications.CountAsync(x=>x.UserId==fixture.SponsorLeader&&x.Link=="/Sponsorship/Request/"+id));
    }
    [Fact]public async Task Assigned_sponsor_members_can_start_and_update_their_negotiations()
    {
        await using var db=fixture.OpenDb();var (_,r)=await Need(db);var request=await db.SponsorshipRequests.SingleAsync(x=>x.Id==r);
        await Ops(db).AssignRequestAsync(r,request.Version,[fixture.SponsorMember,fixture.SponsorMember2],RequestStatus.Assigned);
        var company=await Ops(db).SaveCompanyAsync(new(){Name="Assigned member company "+Guid.NewGuid()});
        var id=await Ops(db,fixture.SponsorMember).SaveOpportunityAsync(new(){CompanyId=company,TermId=fixture.Term,Title="Assigned work",RequestIds=[r],UserIds=[fixture.SponsorMember]});
        var entity=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==id);await Ops(db,fixture.SponsorMember).ChangeOpportunityStatusAsync(id,entity.Version,OpportunityStatus.ToContact,"");
        await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db,fixture.Outsider).ChangeOpportunityStatusAsync(id,entity.Version,OpportunityStatus.Contacted,""));
    }
    [Fact]public async Task Invalid_status_transition_and_lost_without_reason_are_rejected()
    {
        await using var db=fixture.OpenDb();var (_,r)=await Need(db);var id=await Negotiation(db,r);var op=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==id);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).ChangeOpportunityStatusAsync(id,op.Version,OpportunityStatus.Won,""));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).ChangeOpportunityStatusAsync(id,op.Version,OpportunityStatus.Lost,""));
        await Ops(db).ChangeOpportunityStatusAsync(id,op.Version,OpportunityStatus.Lost,"No capacity this term");
        Assert.Equal("No capacity this term",op.LostReason);Assert.True(await db.SponsorshipStatusHistories.AnyAsync(x=>x.OpportunityId==id&&x.Current==OpportunityStatus.Lost&&x.ActorId==fixture.SponsorLeader));
    }
    [Fact]public async Task Interaction_updates_last_contact_without_backdating_latest_contact()
    {
        await using var db=fixture.OpenDb();var (_,r)=await Need(db);var id=await Negotiation(db,r);var op=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==id);var occurred=ClubTime.Local(DateTimeOffset.UtcNow.AddMinutes(-1));
        await Ops(db,fixture.SponsorMember).AddInteractionAsync(new(){OpportunityId=id,Version=op.Version,Summary="Accepted a meeting",OccurredAt=occurred});
        await Ops(db,fixture.SponsorMember).AddInteractionAsync(new(){OpportunityId=id,Version=op.Version,Summary="Older note",OccurredAt=occurred.AddDays(-2)});
        Assert.Equal(ClubTime.ToUtc(occurred),op.LastContactAt);Assert.Equal(2,await db.SponsorshipInteractions.CountAsync(x=>x.OpportunityId==id));
    }
    [Fact]public async Task Approved_agreement_does_not_mean_paid_and_partial_receipts_accumulate()
    {
        await using var db=fixture.OpenDb();var (_,r)=await Need(db);var (a,i)=await Agreement(db,r,SupportKind.Cash,5000);var agreement=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==a);var item=await db.SponsorshipAgreementItems.Include(x=>x.Deliveries).SingleAsync(x=>x.Id==i);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).DeliverAsync(new(){ItemId=i,Version=item.Version,Value=100}));
        await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db).DecideAgreementAsync(a,agreement.Version,true));
        await Approve(db,a);Assert.Equal(0,item.Received);Assert.Equal(AgreementStatus.Approved,agreement.Status);
        var receipt=new DeliveryInput{ItemId=i,Version=item.Version,Value=2000};var first=await Ops(db).DeliverAsync(receipt);Assert.Equal(first,await Ops(db).DeliverAsync(receipt));
        Assert.Equal(AgreementStatus.Partial,agreement.Status);
        await Ops(db).DeliverAsync(new(){ItemId=i,Version=item.Version,Value=3000});Assert.Equal(5000,item.Received);Assert.Equal(AgreementStatus.Delivered,agreement.Status);
        var access=Access(db,fixture.SponsorLeader);var calendar=await new SponsorshipQueries(db,access,new(db,access),TimeProvider.System).CalendarAsync(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(2),fixture.Term);Assert.DoesNotContain(calendar,x=>x.Url=="/Sponsorship/Agreement/"+a&&x.Title.StartsWith("Beklenen destek"));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).DeliverAsync(new(){ItemId=i,Version=item.Version,Value=1}));
    }
    [Fact]public async Task Multiple_firms_fulfil_one_request_and_checklist_waits_for_all_required_needs()
    {
        await using var db=fixture.OpenDb();var(e,r)=await Need(db);var(_,catering)=await Need(db,SupportKind.Catering,100,eventId:e);
        var(a1,_)=await Agreement(db,r,SupportKind.Cash,2500);await Approve(db,a1);
        var request=await db.SponsorshipRequests.SingleAsync(x=>x.Id==r);Assert.Equal(RequestStatus.Partial,request.Status);
        var(a2,_)=await Agreement(db,r,SupportKind.Cash,2500);await Approve(db,a2);Assert.Equal(RequestStatus.Fulfilled,request.Status);
        var checklist=await db.ChecklistItems.SingleAsync(x=>x.EventId==e&&x.IsSponsorship);Assert.Equal(ChecklistStatus.Pending,checklist.Status);
        var(a3,_)=await Agreement(db,catering,SupportKind.Catering,100);await Approve(db,a3);Assert.Equal(ChecklistStatus.Completed,checklist.Status);
    }
    [Fact]public async Task One_support_line_cannot_be_double_allocated_or_counted_in_another_currency()
    {
        await using var db=fixture.OpenDb();var(e,r)=await Need(db);var(_,r2)=await Need(db,eventId:e);var(a,i)=await Agreement(db,r,SupportKind.Cash,5000);var item=await db.SponsorshipAgreementItems.SingleAsync(x=>x.Id==i);
        var need2=await db.SponsorshipRequestItems.FirstAsync(x=>x.RequestId==r2);
        // Link the second need to the conversation, then try to oversubscribe the same 5,000.
        var agreement=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==a);db.SponsorshipOpportunityRequests.Add(new(){OpportunityId=agreement.OpportunityId,RequestId=r2});await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).AllocateAsync(i,item.Version,need2.Id,1));
        var (_,eur)=await Need(db,currency:"EUR");var euroItem=await db.SponsorshipRequestItems.FirstAsync(x=>x.RequestId==eur);db.SponsorshipOpportunityRequests.Add(new(){OpportunityId=agreement.OpportunityId,RequestId=eur});await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).AllocateAsync(i,item.Version,euroItem.Id,100));
    }
    [Fact]public async Task Currency_totals_stay_separate_and_no_support_is_added_twice()
    {
        await using var db=fixture.OpenDb();var(_,r1)=await Need(db,currency:"TRY");var(_,r2)=await Need(db,currency:"EUR");var(a1,_)=await Agreement(db,r1,SupportKind.Cash,5000,"TRY");var(a2,_)=await Agreement(db,r2,SupportKind.Cash,5000,"EUR");await Approve(db,a1);await Approve(db,a2);
        var access=Access(db,fixture.Admin);var query=new SponsorshipQueries(db,access,new(db,access),TimeProvider.System);
        var model=await query.DashboardAsync(new(){CompanyId=(await db.SponsorshipAgreements.Include(x=>x.Opportunity).SingleAsync(x=>x.Id==a2)).Opportunity.CompanyId});
        Assert.Equal("EUR",Assert.Single(model.Money).Currency);Assert.Equal(5000,model.Money[0].Agreed);Assert.Equal(0,model.Money[0].Received);
    }
    [Fact]public async Task Obligation_reuses_common_tasks_and_is_hidden_from_unassigned_peer()
    {
        await using var db=fixture.OpenDb();var(_,r)=await Need(db);var(a,_)=await Agreement(db,r,SupportKind.Cash,5000);await Approve(db,a);
        var input=new SponsorTaskInput{AgreementId=a,CommitteeId=fixture.MediaCommittee,UserId=fixture.MediaMember,Title="Sponsor logo artwork",Evidence="Pending proof"};
        var id=await Ops(db).CreateTaskAsync(input);Assert.Equal(id,await Ops(db).CreateTaskAsync(input));Assert.Single(await db.SponsorObligations.Where(x=>x.WorkItemId==id).ToListAsync());
        Assert.True(await Access(db,fixture.MediaMember).VisibleWork().AnyAsync(x=>x.Id==id));Assert.False(await Access(db,fixture.MediaOther).VisibleWork().AnyAsync(x=>x.Id==id));
        await fixture.Operations(db,fixture.MediaMember).ChangeWorkStatusAsync(id,(await db.WorkItems.SingleAsync(x=>x.Id==id)).Version,Domain.Tasks.WorkStatus.Completed);
        Assert.Equal(Domain.Tasks.WorkStatus.Completed,(await db.SponsorObligations.Include(x=>x.WorkItem).SingleAsync(x=>x.WorkItemId==id)).WorkItem.Status);
        var obligation=await db.SponsorObligations.SingleAsync(x=>x.WorkItemId==id);await Ops(db,fixture.MediaMember).SaveObligationEvidenceAsync(obligation.Id,obligation.Version,"Proof supplied");Assert.Equal("Proof supplied",obligation.Evidence);
        await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db,fixture.MediaOther).SaveObligationEvidenceAsync(obligation.Id,obligation.Version,"Unauthorized change"));
    }
    [Fact]public async Task Event_cancellation_flags_review_and_preserves_agreements()
    {
        await using var db=fixture.OpenDb();var(e,r)=await Need(db);var(a,_)=await Agreement(db,r,SupportKind.Cash,5000);await Approve(db,a);
        var entity=await db.Events.SingleAsync(x=>x.Id==e);var input=fixture.EventInput();input.Id=e;input.Version=entity.Version;input.Status=EventStatus.Cancelled;
        var source=Access(db,fixture.Leader);var sponsor=Ops(db,fixture.Leader);await new ClubOperations(db,source,TimeProvider.System,new NoPush(),sponsor).SaveEventAsync(input);
        Assert.True((await db.SponsorshipRequests.SingleAsync(x=>x.Id==r)).NeedsReview);Assert.Equal(AgreementStatus.Approved,(await db.SponsorshipAgreements.SingleAsync(x=>x.Id==a)).Status);
        Assert.True(await db.Notifications.AnyAsync(x=>x.UserId==fixture.SponsorLeader&&x.DeduplicationKey.StartsWith("event-sponsor:"+e)));
    }
    [Fact]public async Task Sponsor_reminders_are_deduplicated_and_calendar_is_scoped()
    {
        await using var db=fixture.OpenDb();var(_,r)=await Need(db);var id=await Negotiation(db,r);var processor=new SponsorshipReminderProcessor(db,TimeProvider.System,new NoPush(),Options.Create(new SponsorshipReminderOptions()));
        await processor.RunAsync();await processor.RunAsync();Assert.Equal(1,await db.Notifications.CountAsync(x=>x.UserId==fixture.SponsorMember&&x.Link=="/Sponsorship/Opportunity/"+id&&x.DeduplicationKey.StartsWith("sponsor-reminder:")));
        var access=Access(db,fixture.Leader);var query=new SponsorshipQueries(db,access,new(db,access),TimeProvider.System);Assert.Empty(await query.CalendarAsync(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(2),fixture.Term));
    }
    [Fact]public async Task Company_and_negotiation_documents_reject_event_only_users()
    {
        Guid company,op,doc;await using(var db=fixture.OpenDb()){var(_,r)=await Need(db);op=await Negotiation(db,r);company=(await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==op)).CompanyId;var document=new Document{SponsorshipOpportunityId=op,OriginalName="private.pdf",StorageKey=Guid.NewGuid().ToString("N")+".pdf",ContentType="application/pdf",Size=5};db.Documents.Add(document);await db.SaveChangesAsync();doc=document.Id;}
        using var source=await fixture.LoginAsync("leader");foreach(var path in new[]{"/Sponsorship/Company/"+company,"/Sponsorship/Opportunity/"+op,"/Documents/Download/"+doc}){var response=await source.GetAsync(path);Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);Assert.Contains("/Account/Denied",response.Headers.Location!.ToString());}
    }
    [Fact]public async Task Phase_two_pages_render_for_authorized_admin_and_member_scope_is_respected()
    {
        using var admin=await fixture.LoginAsync("admin");foreach(var path in new[]{"/Sponsorship","/Sponsorship/Companies","/Sponsorship/CompanyEdit","/Sponsorship/Requests","/Sponsorship/Opportunities","/Sponsorship/Opportunities?mode=kanban","/Sponsorship/Agreements","/Sponsorship/Deliveries","/Sponsorship/Obligations"})Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync(path)).StatusCode);
    }
    [Fact]public async Task Concurrent_request_replay_creates_one_request_and_one_notification_per_recipient()
    {
        Guid eventId;await using(var setup=fixture.OpenDb())eventId=await fixture.Operations(setup).SaveEventAsync(fixture.EventInput());
        var key=Guid.NewGuid();
        async Task<Guid> Submit(){await using var db=fixture.OpenDb();return await Ops(db,fixture.Leader).SaveRequestAsync(new(){EventId=eventId,OperationKey=key,Title="Concurrent need",Target=5000});}
        var ids=await Task.WhenAll(Submit(),Submit());Assert.Equal(ids[0],ids[1]);await using var check=fixture.OpenDb();Assert.Equal(1,await check.SponsorshipRequests.CountAsync(x=>x.EventId==eventId));Assert.Equal(1,await check.Notifications.CountAsync(x=>x.UserId==fixture.SponsorLeader&&x.Link=="/Sponsorship/Request/"+ids[0]));
    }
    [Fact]public async Task Same_global_company_can_have_opportunities_in_multiple_terms_and_filters_isolate_them()
    {
        await using var db=fixture.OpenDb();var(_,r)=await Need(db);var original=await Negotiation(db,r);var company=(await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==original)).CompanyId;
        var term=new AcademicTerm{Name="Another term "+Guid.NewGuid(),StartsOn=new(2027,9,1),EndsOn=new(2028,8,31)};db.Terms.Add(term);db.Memberships.Add(new(){CommitteeId=fixture.CommitteeB,Term=term,UserId=fixture.SponsorMember});await db.SaveChangesAsync();
        await Ops(db,fixture.Admin).SaveOpportunityAsync(new(){CompanyId=company,TermId=term.Id,Title="New term conversation",UserIds=[fixture.SponsorMember]});
        var access=Access(db,fixture.Admin);var queries=new SponsorshipQueries(db,access,new(db,access),TimeProvider.System);Assert.Equal(2,await db.SponsorshipOpportunities.CountAsync(x=>x.CompanyId==company));Assert.Equal(1,await queries.Opportunities(new(){CompanyId=company,TermId=term.Id}).CountAsync());
    }
    [Fact]public async Task Manual_checklist_cannot_bypass_unfulfilled_required_requests()
    {
        await using var db=fixture.OpenDb();var(e,_)=await Need(db);var item=await db.ChecklistItems.SingleAsync(x=>x.EventId==e&&x.IsSponsorship);var source=Access(db,fixture.Leader);var sponsor=Ops(db,fixture.Leader);var ops=new ClubOperations(db,source,TimeProvider.System,new NoPush(),sponsor);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>ops.SaveChecklistAsync(new(){Id=item.Id,EventId=e,Version=item.Version,Title=item.Title,Status=ChecklistStatus.Completed}));
    }
    [Fact]public async Task Cancelled_agreement_reopens_coverage_and_changed_event_can_be_reviewed_without_changing_contract()
    {
        await using var db=fixture.OpenDb();var(e,r)=await Need(db);var(a,_)=await Agreement(db,r,SupportKind.Cash,5000);await Approve(db,a);var agreement=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==a);await Ops(db,fixture.Admin).DecideAgreementAsync(a,agreement.Version,false);
        Assert.Equal(RequestStatus.Negotiating,(await db.SponsorshipRequests.SingleAsync(x=>x.Id==r)).Status);Assert.Equal(ChecklistStatus.Pending,(await db.ChecklistItems.SingleAsync(x=>x.EventId==e&&x.IsSponsorship)).Status);
        var op=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==agreement.OpportunityId);Assert.True(op.NeedsReview);await Ops(db).AcknowledgeOpportunityAsync(op.Id,op.Version,"Reviewed cancelled contract; follow-up needed");Assert.False(op.NeedsReview);Assert.Equal(AgreementStatus.Cancelled,agreement.Status);
    }
    [Fact]public async Task Assigned_member_can_upload_private_opportunity_document_and_source_member_cannot_download_it()
    {
        Guid op;await using(var db=fixture.OpenDb()){var(_,r)=await Need(db);op=await Negotiation(db,r);}
        using var client=await fixture.LoginAsync("sponsormember");var token=await ClubFixture.TokenAsync(client,"/Account/ChangePassword");using var body=new MultipartFormDataContent();body.Add(new StringContent(op.ToString()),"sponsorshipOpportunityId");body.Add(new StringContent(token),"__RequestVerificationToken");var content=new ByteArrayContent("%PDF-1.4\n% fictional test\n%%EOF"u8.ToArray());content.Headers.ContentType=new("application/pdf");body.Add(content,"file","fictional-offer.pdf");Assert.Equal(HttpStatusCode.Redirect,(await client.PostAsync("/Documents/Upload",body)).StatusCode);
        await using var check=fixture.OpenDb();var doc=await check.Documents.SingleAsync(x=>x.SponsorshipOpportunityId==op);Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/Documents/Download/"+doc.Id)).StatusCode);using var source=await fixture.LoginAsync("member");Assert.Equal(HttpStatusCode.Redirect,(await source.GetAsync("/Documents/Download/"+doc.Id)).StatusCode);
    }
    [Fact]public async Task Shared_agreement_is_allocated_between_event_reports_without_double_counting()
    {
        await using var db=fixture.OpenDb();var(e1,r1)=await Need(db);var(e2,r2)=await Need(db);var(a,i)=await Agreement(db,r1,SupportKind.Cash,5000,allocation:2500);
        var agreement=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==a);db.SponsorshipOpportunityRequests.Add(new(){OpportunityId=agreement.OpportunityId,RequestId=r2});db.SponsorshipOpportunityEvents.Add(new(){OpportunityId=agreement.OpportunityId,EventId=e2});await db.SaveChangesAsync();
        var item=await db.SponsorshipAgreementItems.SingleAsync(x=>x.Id==i);var need=await db.SponsorshipRequestItems.SingleAsync(x=>x.RequestId==r2);await Ops(db).AllocateAsync(i,item.Version,need.Id,2500);await Approve(db,a);await Ops(db).DeliverAsync(new(){ItemId=i,Version=item.Version,Value=1000});
        var access=Access(db,fixture.Admin);var query=new SponsorshipQueries(db,access,new(db,access),TimeProvider.System);
        foreach(var e in new[]{e1,e2}){var model=await query.DashboardAsync(new(){EventId=e});var total=Assert.Single(model.Money);Assert.Equal(2500,total.Agreed);Assert.Equal(500,total.Received);}
        var company=(await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==agreement.OpportunityId)).CompanyId;var global=await query.DashboardAsync(new(){CompanyId=company});Assert.Equal(5000,Assert.Single(global.Money).Agreed);Assert.Equal(1000,global.Money[0].Received);
    }
    private sealed class NoPush:INotificationPush{public Task SendAsync(Guid userId,CancellationToken ct=default)=>Task.CompletedTask;}
}
