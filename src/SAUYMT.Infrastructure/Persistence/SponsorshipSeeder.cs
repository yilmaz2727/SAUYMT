using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Infrastructure.Identity;

namespace SAUYMT.Infrastructure.Persistence;

public sealed class SponsorshipSeeder(ClubDbContext db,UserManager<ApplicationUser> users,IConfiguration configuration)
{
    public async Task SeedAsync(bool development,CancellationToken ct=default)
    {
        if(!development||!configuration.GetValue<bool>("Seed:Enabled")||!configuration.GetValue<bool>("Seed:SponsorshipEnabled"))throw new InvalidOperationException("Sponsorship samples require Development, Seed__Enabled=true and Seed__SponsorshipEnabled=true.");
        var password=configuration["Seed:SponsorshipPassword"];
        if(string.IsNullOrWhiteSpace(password))throw new InvalidOperationException("Supply a generated Seed__SponsorshipPassword; there is no default sample password.");
        var term=await db.Terms.SingleAsync(x=>x.IsActive&&!x.IsArchived,ct);
        var sponsor=await db.Committees.SingleOrDefaultAsync(x=>x.IsSponsorship,ct);
        if(sponsor==null){sponsor=await Committee("Sponsorluk Birimi",ct);sponsor.IsSponsorship=true;await db.SaveChangesAsync(ct);}
        var events=await Committee("Etkinlik Birimi",ct);var media=await Committee("Medya ve Tasarım Birimi",ct);
        var members=new List<ApplicationUser>();
        foreach(var (tag,first,last,role,committee,leader) in new[]{
            ("event-lead","Örnek","Etkinlik Başkanı",ClubRoles.CommitteeLeader,events,true),
            ("sponsor-lead","Örnek","Sponsorluk Başkanı",ClubRoles.CommitteeLeader,sponsor,true),
            ("sponsor-one","Örnek","Sponsorluk Üyesi Bir",ClubRoles.Member,sponsor,false),
            ("sponsor-two","Örnek","Sponsorluk Üyesi İki",ClubRoles.Member,sponsor,false),
            ("media-member","Örnek","Medya Üyesi",ClubRoles.Member,media,false)})
        {
            var email="ornek."+tag+"@example.test";var user=await users.FindByEmailAsync(email);
            if(user==null)
            {
                var id=Guid.NewGuid();user=new(){Id=id,Email=email,UserName=email,EmailConfirmed=true,MustChangePassword=true,Profile=new(){Id=id,FirstName=first,LastName=last,StudentNumber="DEV-"+tag,Department="Örnek · Yazılım Mühendisliği"}};
                DatabaseInitializer.Check(await users.CreateAsync(user,password));DatabaseInitializer.Check(await users.AddToRoleAsync(user,role));
            }
            else if(!await db.Members.AnyAsync(x=>x.Id==user.Id&&x.StudentNumber=="DEV-"+tag,ct))throw new InvalidOperationException("Sample account collides with an existing account; no data was overwritten.");
            if(!await db.Memberships.AnyAsync(x=>x.UserId==user.Id&&x.TermId==term.Id&&x.CommitteeId==committee.Id,ct))db.Memberships.Add(new(){UserId=user.Id,TermId=term.Id,CommitteeId=committee.Id,IsLeader=leader});
            members.Add(user);
        }
        await db.SaveChangesAsync(ct);
        foreach(var (name,owner,kind) in new[]{("Örnek · Kurgusal Bulut Atölyesi",members[2],SupportKind.Cash),("Örnek · Kurgusal Kampüs İkram",members[3],SupportKind.Catering)})
        {
            if(await db.Companies.AnyAsync(x=>x.Name==name,ct))continue;
            var company=new Company{Name=name,NormalizedName=name.ToUpperInvariant(),Sector=kind==SupportKind.Cash?"Örnek yazılım":"Örnek ikram",City="Örnek şehir",Description="Tamamen kurgusal geliştirme kaydıdır; gerçek sponsorluk ilişkisi değildir.",PotentialSupport=kind==SupportKind.Cash?"Örnek maddi destek":"Örnek ikram desteği",Contacts=[new(){Name="Örnek Yetkili",Email="yetkili@example.test",IsPrimary=true},new(){Name="Örnek İkinci Yetkili",Email="ikinci@example.test"}],Assignments=[new(){UserId=owner.Id}]};
            db.Companies.Add(company);db.SponsorshipOpportunities.Add(new(){Company=company,TermId=term.Id,CommitteeId=sponsor.Id,Title="Örnek · İlk firma araştırması",Kind=kind,Notes="Kurgusal geliştirme senaryosu",Assignments=[new(){UserId=owner.Id}],NextContactAt=DateTimeOffset.UtcNow.AddDays(2)});
        }
        await db.SaveChangesAsync(ct);
    }
    private async Task<Committee> Committee(string name,CancellationToken ct)
    {
        var entity=await db.Committees.SingleOrDefaultAsync(x=>x.Name==name,ct);if(entity!=null)return entity;
        entity=new(){Name=name,Description="Geliştirme ortamı başlangıç komitesi"};db.Committees.Add(entity);await db.SaveChangesAsync(ct);return entity;
    }
}
