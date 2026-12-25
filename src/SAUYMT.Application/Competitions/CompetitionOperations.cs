using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Integration;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Operations;
namespace SAUYMT.Application.Competitions;

public sealed class CompetitionOperations(ICompetitionDbContext db,IClubAccess access,CompetitionAccess permissions,TimeProvider clock,INotificationPush push,IPhase3WorkflowHooks? hooks=null)
{
    private readonly HashSet<Guid> pendingPush=[];
    private static string Text(string? value)=>value?.Trim()??"";
    private static void Validate(object input) { var results=new List<ValidationResult>(); if(!Validator.TryValidateObject(input,new ValidationContext(input),results,true))throw new BusinessRuleException(results[0].ErrorMessage??"Alanları kontrol edin."); }
    private static void Check(Entity x,Guid version) { if(x.Version!=version)throw new BusinessRuleException("Kayıt değişmiş. Sayfayı yenileyin."); x.Version=Guid.NewGuid(); }
    private static DateTimeOffset? Utc(DateTime? value)=>value.HasValue?ClubTime.ToUtc(value.Value):null;
    private static void Url(string? value) { if(!string.IsNullOrWhiteSpace(value)&&(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||uri.Scheme is not ("http" or "https")))throw new BusinessRuleException("Bağlantılar http veya https olmalıdır."); }
    private async Task Member(Guid user,CancellationToken ct) { if(!await db.Members.AnyAsync(x=>x.Id==user&&x.IsActive,ct))throw new BusinessRuleException("Aktif kulüp üyesi seçin."); }
    private async Task ScopeMember(Guid user,Guid committee,Guid term,CancellationToken ct) { await Member(user,ct); if(!await db.Memberships.AnyAsync(x=>x.UserId==user&&x.CommitteeId==committee&&x.TermId==term,ct))throw new BusinessRuleException("Araştırma sorumlusu aynı komite ve dönemde olmalıdır."); }
    private async Task Notify(IEnumerable<Guid> recipients,string title,string link,string key,CancellationToken ct)
    {
        foreach(var id in recipients.Distinct())if(!await db.Notifications.AnyAsync(x=>x.DeduplicationKey==key+":"+id,ct)){db.Notifications.Add(new Notification{UserId=id,Title=title,Link=link,DeduplicationKey=key+":"+id});pendingPush.Add(id);}
    }
    private async Task<List<Guid>> Leaders(Guid committee,Guid term,CancellationToken ct)=>await db.Memberships.Where(x=>x.CommitteeId==committee&&x.TermId==term&&x.IsLeader&&x.User.IsActive).Select(x=>x.UserId).ToListAsync(ct);
    private async Task Save(Guid competition,Guid? team,CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        if(hooks!=null) { await hooks.CompetitionChangedAsync(competition,team,ct); await db.SaveChangesAsync(ct); }
    }
    private async Task Push(CancellationToken ct) { foreach(var id in pendingPush)try{await push.SendAsync(id,ct);}catch(OperationCanceledException){throw;}catch { /* Persisted notifications survive transport failure. */ } }
    public async Task<Guid> SaveCategoryAsync(Guid? id,Guid version,string name,bool active,CancellationToken ct=default)
    {
        await permissions.RequireActiveAsync(ct);if(!access.IsBoard)throw new AccessDeniedException(); name=Text(name);if(name.Length is <1 or >180)throw new BusinessRuleException("Kategori adı 1–180 karakter olmalıdır.");
        var normalized=name.Normalize().ToUpperInvariant();if(await db.CompetitionCategories.AnyAsync(x=>x.NormalizedName==normalized&&x.Id!=id,ct))throw new BusinessRuleException("Bu kategori zaten var.");
        var x=id.HasValue?await db.CompetitionCategories.SingleAsync(x=>x.Id==id,ct):new CompetitionCategory();if(id.HasValue)Check(x,version);else db.CompetitionCategories.Add(x);x.Name=name;x.NormalizedName=normalized;x.IsActive=active;await db.SaveChangesAsync(ct);return x.Id;
    }
    public async Task<Guid> SaveCompetitionAsync(CompetitionInput input,CancellationToken ct=default)
    {
        Validate(input);await permissions.RequireScopeAsync(input.CommitteeId,input.TermId,false,ct);await permissions.OpenAsync(input.CommitteeId,input.TermId,ct);
        Competition x;
        if(input.Id.HasValue) { x=await permissions.RequireCompetitionAsync(input.Id.Value,false,ct);if(x.CommitteeId!=input.CommitteeId||x.TermId!=input.TermId)throw new BusinessRuleException("Komite ve dönem değiştirilemez.");if(x.IsArchived)throw new BusinessRuleException("Arşivlenmiş yarışma değiştirilemez.");if(!await access.CanAccessAsync(x.CommitteeId,x.TermId,true,ct)&&x.ResearchOwnerId!=access.UserId)throw new AccessDeniedException();Check(x,input.Version); }
        else { x=new Competition{CommitteeId=input.CommitteeId,TermId=input.TermId};db.Competitions.Add(x);if(!await access.CanAccessAsync(input.CommitteeId,input.TermId,true,ct)&&input.ResearchOwnerId!=access.UserId)throw new AccessDeniedException(); }
        CompetitionRules.ValidateSize(input.MinimumTeamSize,input.MaximumTeamSize);CompetitionRules.ValidateDates(Utc(input.ApplicationOpensAt),Utc(input.ApplicationDeadline),Utc(input.StartsAt),Utc(input.EndsAt),Utc(input.ResultAt));
        if(!Enum.IsDefined(input.Mode)||input.Currency is not ("TRY" or "USD" or "EUR" or "GBP"))throw new BusinessRuleException("Katılım türü veya para birimi geçersiz.");
        if(!await db.CompetitionCategories.AnyAsync(x=>x.Id==input.CategoryId&&x.IsActive,ct))throw new BusinessRuleException("Aktif kategori seçin.");await ScopeMember(input.ResearchOwnerId,input.CommitteeId,input.TermId,ct);
        foreach(var url in new[]{input.OfficialUrl,input.ApplicationUrl,input.SpecificationUrl})Url(url);
        if(input.Id.HasValue) { var max=await db.CompetitionTeams.Where(t=>t.CompetitionId==x.Id&&!t.IsArchived).Select(t=>t.Members.Count(m=>m.IsActive)).ToListAsync(ct);if(max.Any(c=>c>input.MaximumTeamSize))throw new BusinessRuleException("Mevcut takım üyelerinden küçük sınır seçilemez.");if(!input.AllowMultipleTeamsPerMember&&await db.CompetitionTeamMembers.Where(m=>m.Team.CompetitionId==x.Id&&m.IsActive&&!m.Team.IsArchived).GroupBy(m=>m.UserId).AnyAsync(g=>g.Count()>1,ct))throw new BusinessRuleException("Önce aynı yarışmadaki çoklu üyelikleri çözün."); }
        x.Title=input.Title.Trim();x.Organizer=input.Organizer.Trim();x.Description=Text(input.Description);x.CategoryId=input.CategoryId;x.OfficialUrl=input.OfficialUrl;x.ApplicationUrl=input.ApplicationUrl;x.SpecificationUrl=input.SpecificationUrl;
        x.ApplicationOpensAt=Utc(input.ApplicationOpensAt);x.ApplicationDeadline=Utc(input.ApplicationDeadline);x.StartsAt=Utc(input.StartsAt);x.EndsAt=Utc(input.EndsAt);x.ResultAt=Utc(input.ResultAt);x.Country=Text(input.Country);x.City=Text(input.City);x.Mode=input.Mode;x.MinimumTeamSize=input.MinimumTeamSize;x.MaximumTeamSize=input.MaximumTeamSize;x.AllowMultipleTeamsPerMember=input.AllowMultipleTeamsPerMember;x.ParticipationConditions=Text(input.ParticipationConditions);x.ApplicationFee=input.ApplicationFee;x.Currency=input.Currency;x.Rewards=Text(input.Rewards);x.RequiredSkills=Text(input.RequiredSkills);x.SuggestedTechnologies=Text(input.SuggestedTechnologies);x.ResearchOwnerId=input.ResearchOwnerId;x.ResearchNotes=Text(input.ResearchNotes);x.LastVerifiedAt=Utc(input.LastVerifiedAt);
        if(x.LastVerifiedAt>clock.GetUtcNow())throw new BusinessRuleException("Kontrol tarihi gelecekte olamaz.");
        if(!input.Id.HasValue)await Notify(await Leaders(x.CommitteeId,x.TermId,ct),"Yeni yarışma araştırması önerildi","/Competition/Details/"+x.Id,"competition-created:"+x.Id,ct);
        await using var tx=await db.BeginTransactionAsync(ct);await Save(x.Id,null,ct);await tx.CommitAsync(ct);await Push(ct);return x.Id;
    }
    public async Task EvaluateAsync(CompetitionEvaluationInput input,CancellationToken ct=default)
    {
        Validate(input);var x=await permissions.RequireCompetitionAsync(input.CompetitionId,true,ct);Check(x,input.Version);
        if(!Enum.IsDefined(input.Decision)||input.Decision==CompetitionStatus.Archived)throw new BusinessRuleException("Geçerli değerlendirme durumu seçin.");
        if(input.Decision is CompetitionStatus.Approved or CompetitionStatus.Rejected && !access.IsBoard)throw new AccessDeniedException();
        if(input.Decision==CompetitionStatus.Approved&&x.Status is not (CompetitionStatus.Recommended or CompetitionStatus.PendingEvaluation))throw new BusinessRuleException("Önce katılım önerisi veya değerlendirme oluşturun.");
        x.Status=input.Decision;db.CompetitionEvaluations.Add(new CompetitionEvaluation{CompetitionId=x.Id,ReviewerId=access.UserId,ExpertiseFit=input.ExpertiseFit,TeamFeasibility=input.TeamFeasibility,PreparationTime=input.PreparationTime,CostScore=input.CostScore,TechnicalFit=input.TechnicalFit,AcademicValue=input.AcademicValue,CareerValue=input.CareerValue,AwardPotential=input.AwardPotential,Notes=Text(input.Notes),Decision=input.Decision});
        var recipients=await Leaders(x.CommitteeId,x.TermId,ct);recipients.Add(x.ResearchOwnerId);if(input.Decision==CompetitionStatus.Recommended)recipients.AddRange(await db.BoardUserIdsAsync(ct));
        await Notify(recipients,"Yarışma değerlendirmesi güncellendi","/Competition/Details/"+x.Id,"competition-evaluation:"+x.Version,ct);await using var tx=await db.BeginTransactionAsync(ct);await Save(x.Id,null,ct);await tx.CommitAsync(ct);await Push(ct);
    }
    public async Task ArchiveCompetitionAsync(Guid id,Guid version,CancellationToken ct=default) { var x=await permissions.RequireCompetitionAsync(id,true,ct);Check(x,version);x.IsArchived=true;x.Status=CompetitionStatus.Archived;await using var tx=await db.BeginTransactionAsync(ct);await Save(x.Id,null,ct);await tx.CommitAsync(ct); }
    private async Task EnsureTeamMemberEligible(Guid competitionId,Guid teamId,Guid user,bool multiple,CancellationToken ct)
    { await Member(user,ct);if(!multiple&&await db.CompetitionTeamMembers.AnyAsync(m=>m.UserId==user&&m.IsActive&&m.Team.CompetitionId==competitionId&&m.TeamId!=teamId&&!m.Team.IsArchived,ct))throw new BusinessRuleException("Üye bu yarışmada başka bir takımda bulunuyor."); }
    public async Task<Guid> SaveTeamAsync(CompetitionTeamInput input,CancellationToken ct=default)
    {
        Validate(input);CompetitionTeam x;Competition competition;
        if(input.Id.HasValue) { x=await permissions.RequireTeamAsync(input.Id.Value,true,ct);competition=x.Competition;if(x.CompetitionId!=input.CompetitionId)throw new BusinessRuleException("Takımın yarışması değiştirilemez.");Check(x,input.Version);if(x.CaptainId!=input.CaptainId&&!await access.CanAccessAsync(x.CommitteeId,x.TermId,true,ct))throw new AccessDeniedException(); }
        else { competition=await permissions.RequireCompetitionAsync(input.CompetitionId,true,ct);if(competition.Status!=CompetitionStatus.Approved)throw new BusinessRuleException("Önce yarışmaya katılım onaylanmalıdır.");x=new CompetitionTeam{CompetitionId=competition.Id,CommitteeId=competition.CommitteeId,TermId=competition.TermId};db.CompetitionTeams.Add(x); }
        competition.Version=Guid.NewGuid();await EnsureTeamMemberEligible(competition.Id,x.Id,input.CaptainId,competition.AllowMultipleTeamsPerMember,ct);
        foreach(var url in new[]{input.RepositoryUrl,input.DocumentationUrl,input.CommunicationUrl})Url(url);if(input.Currency is not ("TRY" or "USD" or "EUR" or "GBP"))throw new BusinessRuleException("Para birimi geçersiz.");
        var captain=await db.CompetitionTeamMembers.SingleOrDefaultAsync(m=>m.TeamId==x.Id&&m.UserId==input.CaptainId,ct);
        if(captain==null||!captain.IsActive) { var count=await db.CompetitionTeamMembers.CountAsync(m=>m.TeamId==x.Id&&m.IsActive,ct);CompetitionRules.RequireCapacity(count,competition.MaximumTeamSize);if(captain==null)db.CompetitionTeamMembers.Add(new CompetitionTeamMember{TeamId=x.Id,UserId=input.CaptainId,Role="Takım kaptanı"});else{captain.IsActive=true;captain.Role="Takım kaptanı";} }
        x.Name=input.Name.Trim();x.CaptainId=input.CaptainId;x.Mentor=Text(input.Mentor);x.ProjectName=Text(input.ProjectName);x.ProjectDescription=Text(input.ProjectDescription);x.Technologies=Text(input.Technologies);x.RepositoryUrl=input.RepositoryUrl;x.DocumentationUrl=input.DocumentationUrl;x.CommunicationUrl=input.CommunicationUrl;x.EstimatedBudget=input.EstimatedBudget;x.Currency=input.Currency;x.EquipmentNeeds=Text(input.EquipmentNeeds);x.SponsorshipNeeds=Text(input.SponsorshipNeeds);x.PreparationNotes=Text(input.PreparationNotes);
        if(!input.Id.HasValue) { db.CompetitionTeamRegistrations.Add(new CompetitionTeamRegistration{TeamId=x.Id});db.CompetitionChecklistItems.AddRange(CompetitionRules.ChecklistDefaults.Select(title=>new CompetitionChecklistItem{TeamId=x.Id,Title=title})); }
        await using var tx=await db.BeginTransactionAsync(ct);await Save(competition.Id,x.Id,ct);await tx.CommitAsync(ct);return x.Id;
    }
    public async Task SaveMemberAsync(Guid teamId,Guid teamVersion,Guid userId,string role,bool active,CancellationToken ct=default)
    {
        var team=await permissions.RequireTeamAsync(teamId,true,ct);Check(team,teamVersion);await Member(userId,ct);if(Text(role).Length is <1 or >180)throw new BusinessRuleException("Takım rolü 1–180 karakter olmalıdır.");if(!active&&userId==team.CaptainId)throw new BusinessRuleException("Önce kaptanlığı devredin.");
        team.Competition.Version=Guid.NewGuid();var member=await db.CompetitionTeamMembers.SingleOrDefaultAsync(x=>x.TeamId==teamId&&x.UserId==userId,ct);
        if(active){await EnsureTeamMemberEligible(team.CompetitionId,teamId,userId,team.Competition.AllowMultipleTeamsPerMember,ct);if(member==null||!member.IsActive)CompetitionRules.RequireCapacity(await db.CompetitionTeamMembers.CountAsync(x=>x.TeamId==teamId&&x.IsActive,ct),team.Competition.MaximumTeamSize);}
        if(member==null){member=new CompetitionTeamMember{TeamId=teamId,UserId=userId};db.CompetitionTeamMembers.Add(member);}member.Role=Text(role);member.IsActive=active;
        await using var tx=await db.BeginTransactionAsync(ct);await Save(team.CompetitionId,teamId,ct);await tx.CommitAsync(ct);
    }
    public async Task<Guid> SaveOpeningAsync(CompetitionOpeningInput input,CancellationToken ct=default)
    {
        Validate(input);var team=await permissions.RequireTeamAsync(input.TeamId,true,ct);Check(team,input.TeamVersion);if(!Enum.IsDefined(input.Status))throw new BusinessRuleException("İlan durumu geçersiz.");
        var x=input.Id.HasValue?await db.CompetitionTeamOpenings.SingleOrDefaultAsync(x=>x.Id==input.Id&&x.TeamId==team.Id,ct)??throw new AccessDeniedException():new CompetitionTeamOpening{TeamId=team.Id};if(input.Id.HasValue)Check(x,input.Version);else db.CompetitionTeamOpenings.Add(x);
        if(input.Seats>team.Competition.MaximumTeamSize)throw new BusinessRuleException("Kontenjan takım sınırını aşamaz.");if(input.Id.HasValue&&await db.CompetitionTeamApplications.CountAsync(a=>a.OpeningId==x.Id&&a.Status==TeamApplicationStatus.Accepted,ct)>input.Seats)throw new BusinessRuleException("Kontenjan kabul edilen başvurulardan küçük olamaz.");
        x.Role=input.Role.Trim();x.Skills=Text(input.Skills);x.Description=Text(input.Description);x.Seats=input.Seats;x.Deadline=Utc(input.Deadline);x.Status=input.Status;
        await using var tx=await db.BeginTransactionAsync(ct);await Save(team.CompetitionId,team.Id,ct);await tx.CommitAsync(ct);return x.Id;
    }
    public async Task<Guid> ApplyAsync(CompetitionApplicationInput input,CancellationToken ct=default)
    {
        Validate(input);await permissions.RequireActiveAsync(ct);Url(input.PortfolioUrl);
        var opening=await db.CompetitionTeamOpenings.Include(x=>x.Team).ThenInclude(x=>x.Competition).SingleOrDefaultAsync(x=>x.Id==input.OpeningId,ct)??throw new AccessDeniedException();var team=opening.Team;
        await permissions.OpenAsync(team.CommitteeId,team.TermId,ct);if(opening.Status!=TeamOpeningStatus.Open||opening.Deadline<clock.GetUtcNow()||team.IsArchived||team.Competition.IsArchived)throw new BusinessRuleException("İlan başvuruya kapalı.");
        var previous=await db.CompetitionTeamApplications.SingleOrDefaultAsync(x=>x.OpeningId==opening.Id&&x.UserId==access.UserId,ct);if(previous!=null)return previous.Id;
        if(await db.CompetitionTeamMembers.AnyAsync(x=>x.TeamId==team.Id&&x.UserId==access.UserId&&x.IsActive,ct))throw new BusinessRuleException("Zaten bu takımın üyesisiniz.");
        var x=new CompetitionTeamApplication{OpeningId=opening.Id,UserId=access.UserId,Motivation=input.Motivation,Experience=Text(input.Experience),PortfolioUrl=input.PortfolioUrl};db.CompetitionTeamApplications.Add(x);
        await Notify([team.CaptainId],"Yeni takım üyeliği başvurusu","/Competition/Team/"+team.Id,"team-application:"+x.Id,ct);
        await using var tx=await db.BeginTransactionAsync(ct);try{await Save(team.CompetitionId,team.Id,ct);await tx.CommitAsync(ct);}catch(DbUpdateException){await tx.RollbackAsync(ct);db.ClearTracking();var replay=await db.CompetitionTeamApplications.SingleOrDefaultAsync(a=>a.OpeningId==input.OpeningId&&a.UserId==access.UserId,ct);if(replay!=null)return replay.Id;throw;}await Push(ct);return x.Id;
    }
    public async Task ReviewApplicationAsync(Guid applicationId,Guid applicationVersion,Guid teamVersion,bool accept,string notes,CancellationToken ct=default)
    {
        if(notes.Length>4000)throw new BusinessRuleException("Açıklama çok uzun.");var x=await db.CompetitionTeamApplications.Include(x=>x.Opening).SingleOrDefaultAsync(x=>x.Id==applicationId,ct)??throw new AccessDeniedException();var team=await permissions.RequireTeamAsync(x.Opening.TeamId,true,ct);
        if(x.Status==TeamApplicationStatus.Accepted&&accept)return;if(x.Status!=TeamApplicationStatus.Pending)throw new BusinessRuleException("Başvuru daha önce değerlendirildi.");Check(x,applicationVersion);Check(team,teamVersion);x.Opening.Version=Guid.NewGuid();team.Competition.Version=Guid.NewGuid();
        if(accept) { if(x.Opening.Status!=TeamOpeningStatus.Open||x.Opening.Deadline<clock.GetUtcNow())throw new BusinessRuleException("İlan başvuruya kapalı.");await EnsureTeamMemberEligible(team.CompetitionId,team.Id,x.UserId,team.Competition.AllowMultipleTeamsPerMember,ct);CompetitionRules.RequireCapacity(await db.CompetitionTeamMembers.CountAsync(m=>m.TeamId==team.Id&&m.IsActive,ct),team.Competition.MaximumTeamSize);if(await db.CompetitionTeamApplications.CountAsync(a=>a.OpeningId==x.OpeningId&&a.Status==TeamApplicationStatus.Accepted,ct)>=x.Opening.Seats)throw new BusinessRuleException("İlan kontenjanı doldu.");
            var member=await db.CompetitionTeamMembers.SingleOrDefaultAsync(m=>m.TeamId==team.Id&&m.UserId==x.UserId,ct);if(member==null)db.CompetitionTeamMembers.Add(new CompetitionTeamMember{TeamId=team.Id,UserId=x.UserId,Role=x.Opening.Role});else if(member.IsActive)throw new BusinessRuleException("Başvuran zaten takım üyesi.");else { member.IsActive=true;member.Role=x.Opening.Role; }
        }
        x.Status=accept?TeamApplicationStatus.Accepted:TeamApplicationStatus.Rejected;x.ReviewNotes=notes;x.ReviewedAt=clock.GetUtcNow();x.ReviewedById=access.UserId;
        await Notify([x.UserId],accept?"Takım başvurunuz kabul edildi":"Takım başvurunuz sonuçlandı",accept?"/Competition/Team/"+team.Id:"/Competition/Applications","team-application-review:"+x.Id,ct);
        await using var tx=await db.BeginTransactionAsync(ct);await Save(team.CompetitionId,team.Id,ct);await tx.CommitAsync(ct);await Push(ct);
    }
    public async Task SaveRegistrationAsync(CompetitionRegistrationInput input,CancellationToken ct=default)
    {
        Validate(input);var team=await permissions.RequireTeamAsync(input.TeamId,true,ct);Check(team,input.TeamVersion);var x=await db.CompetitionTeamRegistrations.SingleAsync(x=>x.TeamId==team.Id,ct);Check(x,input.Version);
        if(!Enum.IsDefined(input.Status)||!CompetitionRules.CanTransition(x.Status,input.Status))throw new BusinessRuleException("Geçersiz başvuru durumu geçişi.");
        if(input.Status is TeamRegistrationStatus.Complete or TeamRegistrationStatus.Submitted) { var count=await db.CompetitionTeamMembers.CountAsync(m=>m.TeamId==team.Id&&m.IsActive,ct);if(count<team.Competition.MinimumTeamSize||count>team.Competition.MaximumTeamSize)throw new BusinessRuleException("Takım üye sayısı yarışma sınırlarına uygun değil."); }
        if(input.Status>=TeamRegistrationStatus.Submitted&&input.Status!=TeamRegistrationStatus.Withdrawn&&(!input.SubmittedAt.HasValue||string.IsNullOrWhiteSpace(input.Number)))throw new BusinessRuleException("Başvuru numarası ve gönderim tarihi gerekli.");
        if(Utc(input.SubmittedAt)>clock.GetUtcNow()||Utc(input.ResultAt)>clock.GetUtcNow())throw new BusinessRuleException("Gerçek işlem tarihi gelecekte olamaz.");
        var resultChanged=x.ResultVerified!=input.ResultVerified||x.Achievement!=input.Achievement||x.Award!=input.Award||x.ResultAt!=Utc(input.ResultAt);
        if(resultChanged&&(x.ResultVerified||input.ResultVerified)&&!await access.CanAccessAsync(team.CommitteeId,team.TermId,true,ct))throw new AccessDeniedException();
        x.Status=input.Status;x.Number=Text(input.Number);x.SubmittedAt=Utc(input.SubmittedAt);x.ResultAt=Utc(input.ResultAt);x.EvaluationNotes=Text(input.EvaluationNotes);x.Achievement=Text(input.Achievement);x.Award=Text(input.Award);x.ResultVerified=input.ResultVerified;if(resultChanged){x.VerifiedById=input.ResultVerified?access.UserId:null;x.VerifiedAt=input.ResultVerified?clock.GetUtcNow():null;}
        if(x.ResultVerified&&(!x.ResultAt.HasValue||string.IsNullOrWhiteSpace(x.Achievement)&&string.IsNullOrWhiteSpace(x.Award)))throw new BusinessRuleException("Doğrulama için sonuç tarihi ve başarı/ödül bilgisi gerekli.");
        await using var tx=await db.BeginTransactionAsync(ct);await Save(team.CompetitionId,team.Id,ct);await tx.CommitAsync(ct);
    }
    public async Task SaveChecklistAsync(CompetitionChecklistInput input,CancellationToken ct=default)
    {
        Validate(input);var team=await permissions.RequireTeamAsync(input.TeamId,true,ct);Check(team,input.TeamVersion);if(!Enum.IsDefined(input.Status))throw new BusinessRuleException("Kontrol durumu geçersiz.");if(input.ResponsibleId.HasValue&&!await db.CompetitionTeamMembers.AnyAsync(m=>m.TeamId==team.Id&&m.UserId==input.ResponsibleId&&m.IsActive&&m.User.IsActive,ct))throw new BusinessRuleException("Sorumlu aktif takım üyesi olmalıdır.");
        var x=input.Id.HasValue?await db.CompetitionChecklistItems.SingleOrDefaultAsync(x=>x.Id==input.Id&&x.TeamId==team.Id,ct)??throw new AccessDeniedException():new CompetitionChecklistItem{TeamId=team.Id};if(input.Id.HasValue)Check(x,input.Version);else db.CompetitionChecklistItems.Add(x);
        x.Title=input.Title.Trim();x.Description=Text(input.Description);x.ResponsibleId=input.ResponsibleId;x.DueAt=Utc(input.DueAt);x.IsRequired=input.IsRequired;x.Status=input.Status;x.CompletedAt=input.Status==ChecklistStatus.Completed?x.CompletedAt??clock.GetUtcNow():null;
        await using var tx=await db.BeginTransactionAsync(ct);await Save(team.CompetitionId,team.Id,ct);await tx.CommitAsync(ct);
    }
    public async Task SaveStageAsync(CompetitionStageInput input,CancellationToken ct=default)
    {
        Validate(input);var competition=await permissions.RequireCompetitionAsync(input.CompetitionId,true,ct);Check(competition,input.CompetitionVersion);if(input.Deadline.HasValue&&input.StartsAt.HasValue&&input.Deadline<input.StartsAt)throw new BusinessRuleException("Aşama bitişi başlangıçtan önce olamaz.");
        var x=input.Id.HasValue?await db.CompetitionStages.SingleOrDefaultAsync(x=>x.Id==input.Id&&x.CompetitionId==competition.Id,ct)??throw new AccessDeniedException():new CompetitionStage{CompetitionId=competition.Id};if(input.Id.HasValue)Check(x,input.Version);else db.CompetitionStages.Add(x);x.Title=input.Title.Trim();x.Order=input.Order;x.StartsAt=Utc(input.StartsAt);x.Deadline=Utc(input.Deadline);x.IsArchived=input.IsArchived;
        await using var tx=await db.BeginTransactionAsync(ct);await Save(competition.Id,null,ct);await tx.CommitAsync(ct);
    }
    public async Task SaveStageResultAsync(CompetitionStageResultInput input,CancellationToken ct=default)
    {
        Validate(input);var team=await permissions.RequireTeamAsync(input.TeamId,true,ct);Check(team,input.TeamVersion);if(!await db.CompetitionStages.AnyAsync(x=>x.Id==input.StageId&&x.CompetitionId==team.CompetitionId&&!x.IsArchived,ct))throw new AccessDeniedException();if(input.IsVerified&&!await access.CanAccessAsync(team.CommitteeId,team.TermId,true,ct))throw new AccessDeniedException();
        var x=input.Id.HasValue?await db.CompetitionTeamStageResults.SingleOrDefaultAsync(x=>x.Id==input.Id&&x.TeamId==team.Id&&x.StageId==input.StageId,ct)??throw new AccessDeniedException():new CompetitionTeamStageResult{TeamId=team.Id,StageId=input.StageId};if(input.Id.HasValue)Check(x,input.Version);else db.CompetitionTeamStageResults.Add(x);if(x.IsVerified&&!await access.CanAccessAsync(team.CommitteeId,team.TermId,true,ct))throw new AccessDeniedException();x.Result=input.Result;x.IsVerified=input.IsVerified;x.ResultAt=Utc(input.ResultAt);x.RecordedById=access.UserId;if(x.ResultAt>clock.GetUtcNow())throw new BusinessRuleException("Sonuç tarihi gelecekte olamaz.");
        await using var tx=await db.BeginTransactionAsync(ct);await Save(team.CompetitionId,team.Id,ct);await tx.CommitAsync(ct);
    }
    public async Task ArchiveTeamAsync(Guid id,Guid version,CancellationToken ct=default) { var x=await permissions.RequireTeamAsync(id,true,ct);Check(x,version);x.IsArchived=true;await using var tx=await db.BeginTransactionAsync(ct);await Save(x.CompetitionId,x.Id,ct);await tx.CommitAsync(ct); }
}
