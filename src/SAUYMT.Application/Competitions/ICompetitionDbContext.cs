using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Competitions;
namespace SAUYMT.Application.Competitions;
public interface ICompetitionDbContext : IClubDbContext
{
    DbSet<Competition> Competitions { get; }
    DbSet<CompetitionCategory> CompetitionCategories { get; }
    DbSet<CompetitionEvaluation> CompetitionEvaluations { get; }
    DbSet<CompetitionStage> CompetitionStages { get; }
    DbSet<CompetitionTeam> CompetitionTeams { get; }
    DbSet<CompetitionTeamMember> CompetitionTeamMembers { get; }
    DbSet<CompetitionTeamOpening> CompetitionTeamOpenings { get; }
    DbSet<CompetitionTeamApplication> CompetitionTeamApplications { get; }
    DbSet<CompetitionTeamRegistration> CompetitionTeamRegistrations { get; }
    DbSet<CompetitionTeamStageResult> CompetitionTeamStageResults { get; }
    DbSet<CompetitionChecklistItem> CompetitionChecklistItems { get; }
}