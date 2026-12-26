using Microsoft.EntityFrameworkCore;
using SAUYMT.Domain.Competitions;
namespace SAUYMT.Infrastructure.Persistence;
internal static class CompetitionMapping
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<CompetitionCategory>().HasIndex(x=>x.NormalizedName).IsUnique();
        b.Entity<Competition>().HasAlternateKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<Competition>().HasIndex(x=>new{x.TermId,x.CommitteeId,x.Status,x.ApplicationDeadline});
        b.Entity<Competition>().ToTable(t=>t.HasCheckConstraint("CK_Competition_TeamSize","\"MinimumTeamSize\" >= 1 AND \"MaximumTeamSize\" >= \"MinimumTeamSize\" AND \"MaximumTeamSize\" <= 100"));
        b.Entity<Competition>().ToTable(t=>t.HasCheckConstraint("CK_Competition_Dates","(\"ApplicationOpensAt\" IS NULL OR \"ApplicationDeadline\" IS NULL OR \"ApplicationDeadline\" >= \"ApplicationOpensAt\") AND (\"StartsAt\" IS NULL OR \"EndsAt\" IS NULL OR \"EndsAt\" >= \"StartsAt\") AND (\"ResultAt\" IS NULL OR \"EndsAt\" IS NULL OR \"ResultAt\" >= \"EndsAt\")"));
        b.Entity<Competition>().ToTable(t=>t.HasCheckConstraint("CK_Competition_Fee","\"ApplicationFee\" >= 0 AND \"Currency\" IN ('TRY','USD','EUR','GBP')"));
        b.Entity<CompetitionTeam>().HasOne(x=>x.Competition).WithMany(x=>x.Teams).HasForeignKey(x=>new{x.CompetitionId,x.CommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<CompetitionTeam>().HasAlternateKey(x=>new{x.Id,x.CompetitionId});
        b.Entity<CompetitionTeam>().HasAlternateKey(x=>new{x.Id,x.CommitteeId,x.TermId});
        b.Entity<CompetitionTeam>().Ignore(x=>x.PreparationPercent);
        b.Entity<CompetitionTeam>().ToTable(t=>t.HasCheckConstraint("CK_CompetitionTeam_Budget","\"EstimatedBudget\" >= 0 AND \"Currency\" IN ('TRY','USD','EUR','GBP')"));
        b.Entity<CompetitionTeamMember>().HasIndex(x=>new{x.TeamId,x.UserId}).IsUnique();
        b.Entity<CompetitionTeamOpening>().HasIndex(x=>new{x.Status,x.Deadline});
        b.Entity<CompetitionTeamOpening>().ToTable(t=>t.HasCheckConstraint("CK_CompetitionOpening_Seats","\"Seats\" >= 1 AND \"Seats\" <= 100"));
        b.Entity<CompetitionTeamApplication>().HasIndex(x=>new{x.OpeningId,x.UserId}).IsUnique();
        b.Entity<CompetitionTeamRegistration>().HasOne(x=>x.Team).WithOne(x=>x.Registration).HasForeignKey<CompetitionTeamRegistration>(x=>x.TeamId);
        b.Entity<CompetitionTeamStageResult>().HasIndex(x=>new{x.TeamId,x.StageId}).IsUnique();
        b.Entity<CompetitionStage>().HasIndex(x=>new{x.CompetitionId,x.Order});
        foreach(var type in new[]{typeof(Competition),typeof(CompetitionCategory),typeof(CompetitionTeam),typeof(CompetitionTeamOpening),typeof(CompetitionTeamApplication),typeof(CompetitionTeamRegistration),typeof(CompetitionEvaluation),typeof(CompetitionStage),typeof(CompetitionTeamStageResult),typeof(CompetitionChecklistItem),typeof(CompetitionTeamMember)})
        foreach(var p in b.Entity(type).Metadata.GetProperties())
        {
            if(p.ClrType==typeof(string))p.SetMaxLength(p.Name.Contains("Url")?500:p.Name is "Title" or "Name" or "NormalizedName" or "Organizer" or "Role" or "Mentor" or "ProjectName" or "Number" or "Country" or "City"?180:p.Name=="Currency"?3:4000);
            if(p.ClrType==typeof(decimal)){p.SetPrecision(18);p.SetScale(2);}
        }
    }
}