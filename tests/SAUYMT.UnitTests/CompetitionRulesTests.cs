using SAUYMT.Domain.Common;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Events;
namespace SAUYMT.UnitTests;
public sealed class CompetitionRulesTests
{
    [Fact]public void Unannounced_dates_remain_nullable()=>CompetitionRules.ValidateDates(null,null,null,null,null);
    [Fact]public void Deadline_cannot_precede_application_opening(){var t=DateTimeOffset.UtcNow;Assert.Throws<BusinessRuleException>(()=>CompetitionRules.ValidateDates(t,t.AddDays(-1),null,null,null));}
    [Fact]public void Result_cannot_precede_competition_end(){var t=DateTimeOffset.UtcNow;Assert.Throws<BusinessRuleException>(()=>CompetitionRules.ValidateDates(null,null,t,t.AddDays(1),t));}
    [Theory][InlineData(0,3)][InlineData(4,3)][InlineData(1,101)]public void Invalid_team_limits_are_rejected(int min,int max)=>Assert.Throws<BusinessRuleException>(()=>CompetitionRules.ValidateSize(min,max));
    [Fact]public void Full_team_rejects_new_member()=>Assert.Throws<BusinessRuleException>(()=>CompetitionRules.RequireCapacity(5,5));
    [Theory][InlineData(TeamRegistrationStatus.Forming,TeamRegistrationStatus.Submitted)][InlineData(TeamRegistrationStatus.Withdrawn,TeamRegistrationStatus.Preparing)][InlineData(TeamRegistrationStatus.Completed,TeamRegistrationStatus.Finalist)]public void Registration_cannot_skip_or_reopen_terminal_states(TeamRegistrationStatus from,TeamRegistrationStatus to)=>Assert.False(CompetitionRules.CanTransition(from,to));
    [Fact]public void Preparation_excludes_not_applicable(){var team=new CompetitionTeam{Checklist=[new(){Status=ChecklistStatus.Completed},new(){Status=ChecklistStatus.Pending},new(){Status=ChecklistStatus.NotApplicable}]};Assert.Equal(50,team.PreparationPercent);}
    [Fact]public void Registration_has_separate_status_from_evaluation(){Assert.True(CompetitionRules.CanTransition(TeamRegistrationStatus.Waiting,TeamRegistrationStatus.Accepted));Assert.True(CompetitionRules.CanTransition(TeamRegistrationStatus.Finalist,TeamRegistrationStatus.Completed));}
}