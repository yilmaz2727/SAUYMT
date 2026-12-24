using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Notifications;
using SAUYMT.Infrastructure.Identity;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.IntegrationTests;

[Collection("postgres")]
public sealed class OperationsTests(ClubFixture fixture)
{
    [Fact] public async Task Event_creation_persists_default_checklist_and_utc_times()
    {
        await using var db = fixture.OpenDb(); var input = fixture.EventInput();
        var id = await fixture.Operations(db).SaveEventAsync(input);
        db.ChangeTracker.Clear(); var entity = await db.Events.Include(x => x.Checklist).SingleAsync(x => x.Id == id);
        Assert.Equal(14, entity.Checklist.Count); Assert.Equal(0, entity.PreparationPercent); Assert.Equal(10, entity.StartsAt.Hour);
        Assert.Equal(TimeSpan.Zero, entity.StartsAt.Offset);
        Assert.True(await db.AuditLogs.AnyAsync(x => x.EntityId == id && x.Action == "Added"));
    }
    [Fact] public async Task Event_validation_rejects_reversed_dates()
    {
        await using var db = fixture.OpenDb(); var input = fixture.EventInput(); input.EndsAt = input.StartsAt.AddMinutes(-1);
        await Assert.ThrowsAsync<BusinessRuleException>(() => fixture.Operations(db).SaveEventAsync(input));
    }
    [Fact] public async Task Leader_cannot_manage_another_committee_even_with_global_leader_role()
    {
        await using var db = fixture.OpenDb(); var access = fixture.Access(db, fixture.Leader, ClubRoles.CommitteeLeader);
        Assert.True(await access.CanAccessAsync(fixture.CommitteeA, fixture.Term, true));
        Assert.False(await access.CanAccessAsync(fixture.CommitteeB, fixture.Term, false));
        var input = fixture.EventInput(); input.CommitteeId = fixture.CommitteeB; input.ResponsibleId = fixture.Outsider;
        await Assert.ThrowsAsync<AccessDeniedException>(() => fixture.Operations(db).SaveEventAsync(input));
    }
    [Fact] public async Task Membership_grants_read_but_not_management_and_board_can_cross_committees()
    {
        await using var db = fixture.OpenDb();
        var member = fixture.Access(db, fixture.Member, ClubRoles.Member);
        Assert.True(await member.CanAccessAsync(fixture.CommitteeA, fixture.Term, false));
        Assert.False(await member.CanAccessAsync(fixture.CommitteeA, fixture.Term, true));
        Assert.True(await fixture.Access(db, fixture.Admin, ClubRoles.SuperAdmin).CanAccessAsync(fixture.CommitteeB, fixture.Term, true));
    }
    [Fact] public async Task Checklist_updates_exclude_not_applicable_and_block_premature_ready_state()
    {
        await using var db = fixture.OpenDb(); var input = fixture.EventInput(); var ops = fixture.Operations(db);
        var id = await ops.SaveEventAsync(input);
        var entity = await db.Events.Include(x => x.Checklist).SingleAsync(x => x.Id == id);
        foreach (var item in entity.Checklist.ToArray())
            await ops.SaveChecklistAsync(new() { Id = item.Id, EventId = id, Version = item.Version, Title = item.Title, IsRequired = true, Status = item == entity.Checklist[0] ? ChecklistStatus.Completed : ChecklistStatus.NotApplicable });
        Assert.Equal(100, entity.PreparationPercent);
        input.Id = id; input.Version = entity.Version; input.Status = EventStatus.Ready;
        await ops.SaveEventAsync(input);
        var first = entity.Checklist[0];
        await Assert.ThrowsAsync<BusinessRuleException>(() => ops.SaveChecklistAsync(new() { Id = first.Id, EventId = id, Version = first.Version, Title = first.Title, IsRequired = true, Status = ChecklistStatus.Pending }));
    }
    [Fact] public async Task Assignment_deduplicates_input_and_notifies_once_for_unchanged_assignees()
    {
        await using var db = fixture.OpenDb(); var input = fixture.WorkInput(); input.AssigneeIds = [fixture.Member, fixture.Member];
        var ops = fixture.Operations(db); var id = await ops.SaveWorkAsync(input);
        var task = await db.WorkItems.Include(x => x.Assignments).SingleAsync(x => x.Id == id);
        Assert.Single(task.Assignments);
        input.Id = id; input.Version = task.Version; await ops.SaveWorkAsync(input);
        Assert.Equal(1, await db.Notifications.CountAsync(x => x.Link == "/Work/Details/" + id));
        input.Version = task.Version; input.AssigneeIds = [fixture.Leader]; await ops.SaveWorkAsync(input);
        db.ChangeTracker.Clear();
        var changed = await db.WorkItems.Include(x => x.Assignments).SingleAsync(x => x.Id == id);
        Assert.Equal(fixture.Leader, Assert.Single(changed.Assignments).UserId);
    }
    [Fact] public async Task Assignment_to_another_committee_member_is_rejected()
    {
        await using var db = fixture.OpenDb(); var input = fixture.WorkInput(); input.AssigneeIds = [fixture.Outsider];
        await Assert.ThrowsAsync<BusinessRuleException>(() => fixture.Operations(db).SaveWorkAsync(input));
    }
    [Fact] public async Task Assigned_member_can_change_status_and_history_is_recorded()
    {
        await using var db = fixture.OpenDb(); var ops = fixture.Operations(db); var id = await ops.SaveWorkAsync(fixture.WorkInput());
        var task = await db.WorkItems.SingleAsync(x => x.Id == id);
        await fixture.Operations(db, fixture.Member).ChangeWorkStatusAsync(id, task.Version, WorkStatus.Completed);
        Assert.NotNull(task.CompletedAt); Assert.Equal(WorkStatus.Completed, task.Status);
        Assert.Single(await db.WorkHistory.Where(x => x.WorkItemId == id).ToListAsync());
    }
    [Fact] public async Task Reminder_reprocessing_does_not_duplicate_notifications()
    {
        await using var db = fixture.OpenDb(); var input = fixture.WorkInput(); input.DueAt = DateTime.Today.AddDays(-1);
        var id = await fixture.Operations(db).SaveWorkAsync(input);
        var processor = new ReminderProcessor(db, TimeProvider.System, new NoPush());
        await processor.RunAsync(); await processor.RunAsync();
        Assert.Equal(1, await db.Notifications.CountAsync(x => x.Link == "/Work/Details/" + id && x.DeduplicationKey.StartsWith("deadline:")));
    }
    [Fact] public async Task Stale_form_version_is_rejected()
    {
        await using var db = fixture.OpenDb(); var input = fixture.EventInput(); var ops = fixture.Operations(db); var id = await ops.SaveEventAsync(input);
        input.Id = id; input.Version = Guid.NewGuid();
        await Assert.ThrowsAsync<BusinessRuleException>(() => ops.SaveEventAsync(input));
    }
    [Fact] public async Task Concurrent_database_writes_cannot_silently_overwrite()
    {
        await using var first = fixture.OpenDb(); var id = await fixture.Operations(first).SaveEventAsync(fixture.EventInput());
        await using var second = fixture.OpenDb(); var b = await second.Events.SingleAsync(x => x.Id == id);
        var a = await first.Events.SingleAsync(x => x.Id == id); a.Title = "First writer"; await first.SaveChangesAsync();
        b.Title = "Second writer"; await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
    [Fact] public async Task Archived_event_is_readable_but_cannot_be_edited()
    {
        await using var db = fixture.OpenDb(); var input = fixture.EventInput(); var ops = fixture.Operations(db); var id = await ops.SaveEventAsync(input);
        var entity = await db.Events.SingleAsync(x => x.Id == id); await ops.ArchiveEventAsync(id, entity.Version);
        input.Id = id; input.Version = entity.Version;
        await Assert.ThrowsAsync<BusinessRuleException>(() => ops.SaveEventAsync(input));
        Assert.True(await fixture.Access(db, fixture.Leader).VisibleEvents().AnyAsync(x => x.Id == id));
    }
    [Fact] public async Task Database_blocks_duplicate_membership_and_cross_committee_event_link()
    {
        await using (var db = fixture.OpenDb())
        {
            db.Memberships.Add(new() { UserId = fixture.Member, CommitteeId = fixture.CommitteeA, TermId = fixture.Term });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
        await using (var db = fixture.OpenDb())
        {
            var eventId = await fixture.Operations(db).SaveEventAsync(fixture.EventInput());
            db.WorkItems.Add(new() { Title = "Invalid link", CommitteeId = fixture.CommitteeB, TermId = fixture.Term, EventId = eventId, DueAt = DateTimeOffset.UtcNow });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }
    [Fact] public async Task Authentication_csrf_and_logout_are_enforced()
    {
        using var anonymous = fixture.Factory.CreateClient(new() { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Redirect, (await anonymous.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = "leader@example.test", ["Password"] = fixture.Password }))).StatusCode);
        using var client = await fixture.LoginAsync("leader");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
        var token = await ClubFixture.TokenAsync(client, "/Account/ChangePassword");
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/")).StatusCode);
    }
    [Fact] public async Task Http_resource_and_document_access_does_not_cross_committee_boundaries()
    {
        Guid eventId, workId, docId;
        await using (var db = fixture.OpenDb())
        {
            eventId = await fixture.Operations(db).SaveEventAsync(fixture.EventInput());
            workId = await fixture.Operations(db).SaveWorkAsync(fixture.WorkInput());
            var doc = new Document { WorkItemId = workId, OriginalName = "test.pdf", StorageKey = Guid.NewGuid().ToString("N") + ".pdf", ContentType = "application/pdf", Size = 5 }; db.Documents.Add(doc); await db.SaveChangesAsync(); docId = doc.Id;
        }
        using var outsider = await fixture.LoginAsync("outsider");
        foreach (var path in new[] { $"/Events/Details/{eventId}", $"/Events/Edit/{eventId}", $"/Work/Details/{workId}", $"/Documents/Download/{docId}", "/Users", "/Terms" })
        {
            var response = await outsider.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); Assert.Contains("/Account/Denied", response.Headers.Location!.ToString());
        }
    }
    [Fact] public async Task Core_pages_and_calendar_render_from_postgres()
    {
        using var admin = await fixture.LoginAsync("admin");
        foreach (var path in new[] { "/", "/Home/Calendar", "/Events", "/Events/Edit", "/Work", "/Work?mode=kanban", "/Work/Edit", "/Committees", "/Terms", "/Terms/Edit", "/Users", "/Users/Edit", "/Notifications", "/Account/ChangePassword" })
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(path)).StatusCode);
        var range = "/Home/CalendarData?start=2027-02-01T00:00:00Z&end=2027-03-01T00:00:00Z";
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(range)).StatusCode);
    }
    [Fact] public async Task Archived_term_blocks_new_operations_and_existing_edits()
    {
        await using var db = fixture.OpenDb();
        var term = new AcademicTerm { Name = "Archive test " + Guid.NewGuid(), StartsOn = new(2025, 9, 1), EndsOn = new(2026, 8, 31) };
        db.Terms.Add(term); db.Memberships.Add(new() { CommitteeId = fixture.CommitteeA, Term = term, UserId = fixture.Leader, IsLeader = true }); await db.SaveChangesAsync();
        var input = fixture.EventInput(); input.TermId = term.Id;
        var ops = fixture.Operations(db); var id = await ops.SaveEventAsync(input);
        var entity = await db.Events.SingleAsync(x => x.Id == id); input.Id = id; input.Version = entity.Version;
        term.IsArchived = true; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(() => ops.SaveEventAsync(input));
        input.Id = Guid.Empty; await Assert.ThrowsAsync<BusinessRuleException>(() => ops.SaveEventAsync(input));
    }
    [Fact] public async Task Spoofed_file_content_is_rejected_and_opaque_storage_keys_block_traversal()
    {
        Guid id; await using (var db = fixture.OpenDb()) id = await fixture.Operations(db).SaveWorkAsync(fixture.WorkInput());
        using var client = await fixture.LoginAsync("leader");
        var token = await ClubFixture.TokenAsync(client, "/Account/ChangePassword");
        using var multipart = new MultipartFormDataContent();
        multipart.Add(new StringContent(id.ToString()), "workItemId"); multipart.Add(new StringContent(token), "__RequestVerificationToken");
        var file = new ByteArrayContent("<html>not a PDF</html>"u8.ToArray()); file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf"); multipart.Add(file, "file", "spoof.pdf");
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync("/Documents/Upload", multipart)).StatusCode);
        await using var check = fixture.OpenDb(); Assert.False(await check.Documents.AnyAsync(x => x.WorkItemId == id));
        using var scope = fixture.Factory.Services.CreateScope(); var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => storage.OpenAsync("../../appsettings.json"));
    }
    [Fact] public async Task Inactive_account_loses_an_existing_session()
    {
        var name = "inactive" + Guid.NewGuid().ToString("N"); var userId = await CreateUserAsync(name, false);
        using var client = await fixture.LoginAsync(name);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
        await using (var db = fixture.OpenDb()) { var profile = await db.Members.SingleAsync(x => x.Id == userId); profile.IsActive = false; await db.SaveChangesAsync(); }
        var response = await client.GetAsync("/"); Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }
    [Fact] public async Task Initial_password_must_be_changed_before_accessing_the_workspace()
    {
        var name = "firstlogin" + Guid.NewGuid().ToString("N"); await CreateUserAsync(name, true);
        using var client = await fixture.LoginAsync(name);
        var response = await client.GetAsync("/"); Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); Assert.Contains("/Account/ChangePassword", response.Headers.Location!.ToString());
        var token = await ClubFixture.TokenAsync(client, "/Account/ChangePassword");
        var newPassword = "New!" + Guid.NewGuid().ToString("N");
        var change = await client.PostAsync("/Account/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string> { ["CurrentPassword"] = fixture.Password, ["NewPassword"] = newPassword, ["ConfirmPassword"] = newPassword, ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, change.StatusCode); Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
    }
    [Fact] public async Task Identity_locks_account_after_five_failed_attempts()
    {
        var name = "locked" + Guid.NewGuid().ToString("N"); var id = await CreateUserAsync(name, false);
        using var scope = fixture.Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var user = (await users.FindByIdAsync(id.ToString()))!;
        for (var i = 0; i < 5; i++) await signIn.CheckPasswordSignInAsync(user, "incorrect", lockoutOnFailure: true);
        Assert.True(await users.IsLockedOutAsync(user));
        Assert.True((await signIn.CheckPasswordSignInAsync(user, fixture.Password, lockoutOnFailure: true)).IsLockedOut);
    }
    private async Task<Guid> CreateUserAsync(string name, bool mustChange)
    {
        using var scope = fixture.Factory.Services.CreateScope(); var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var id = Guid.NewGuid(); var user = new ApplicationUser { Id = id, UserName = name + "@example.test", Email = name + "@example.test", EmailConfirmed = true, MustChangePassword = mustChange, Profile = new() { Id = id, FirstName = name, LastName = "Test", StudentNumber = name } };
        DatabaseInitializer.Check(await users.CreateAsync(user, fixture.Password)); DatabaseInitializer.Check(await users.AddToRoleAsync(user, ClubRoles.Member)); return id;
    }
    private sealed class NoPush : INotificationPush { public Task SendAsync(Guid userId, CancellationToken ct = default) => Task.CompletedTask; }
}
