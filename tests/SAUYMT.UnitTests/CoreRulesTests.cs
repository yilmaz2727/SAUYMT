using SAUYMT.Application.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.UnitTests;

public sealed class CoreRulesTests
{
    [Fact] public void Empty_checklist_is_zero() => Assert.Equal(0, ChecklistProgress.Calculate([]));
    [Fact] public void Non_applicable_items_do_not_dilute_progress() => Assert.Equal(50, ChecklistProgress.Calculate([ChecklistStatus.Completed, ChecklistStatus.Pending, ChecklistStatus.NotApplicable]));
    [Fact] public void All_non_applicable_is_zero() => Assert.Equal(0, ChecklistProgress.Calculate([ChecklistStatus.NotApplicable]));
    [Fact] public void All_complete_is_one_hundred() => Assert.Equal(100, ChecklistProgress.Calculate([ChecklistStatus.Completed, ChecklistStatus.Completed]));
    [Fact] public void Progress_rounds_consistently() => Assert.Equal(33, ChecklistProgress.Calculate([ChecklistStatus.Completed, ChecklistStatus.Pending, ChecklistStatus.Pending]));
    [Theory]
    [InlineData(WorkStatus.Todo, true)] [InlineData(WorkStatus.InProgress, true)] [InlineData(WorkStatus.Blocked, true)]
    [InlineData(WorkStatus.InReview, true)] [InlineData(WorkStatus.Completed, false)] [InlineData(WorkStatus.Cancelled, false)]
    public void Overdue_excludes_finished_work(WorkStatus status, bool expected)
    {
        var now = DateTimeOffset.Parse("2026-12-23T10:00:00Z");
        Assert.Equal(expected, new WorkItem { DueAt = now.AddMinutes(-1), Status = status }.IsOverdue(now));
    }
    [Fact] public void Deadline_itself_is_not_overdue()
    {
        var now = DateTimeOffset.UtcNow; Assert.False(new WorkItem { DueAt = now }.IsOverdue(now));
    }
    [Theory] [InlineData(1, 9)] [InlineData(7, 9)] [InlineData(12, 9)]
    public void Istanbul_conversion_is_utc_plus_three(int month, int hour)
    {
        var local = new DateTime(2026, month, 12, hour, 30, 0);
        var utc = ClubTime.ToUtc(local);
        Assert.Equal(TimeSpan.Zero, utc.Offset); Assert.Equal(hour - 3, utc.Hour);
        Assert.Equal(local, ClubTime.Local(utc));
    }
    [Fact] public void Istanbul_midnight_maps_to_previous_utc_date()
    {
        var utc = ClubTime.ToUtc(new(2026, 1, 1, 0, 15, 0));
        Assert.Equal(DateTimeOffset.Parse("2025-12-31T21:15:00Z"), utc);
    }
}
