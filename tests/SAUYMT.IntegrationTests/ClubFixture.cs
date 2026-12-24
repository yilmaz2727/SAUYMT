using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Membership;
using SAUYMT.Infrastructure.Authorization;
using SAUYMT.Infrastructure.Identity;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.IntegrationTests;

[CollectionDefinition("postgres")]
public sealed class PostgresCollection : ICollectionFixture<ClubFixture>;

public sealed class ClubFixture : IAsyncLifetime
{
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public string ConnectionString { get; private set; } = "";
    private string adminConnection = "";
    private readonly string databaseName = "sauymt_tests_" + Guid.NewGuid().ToString("N");
    public readonly Guid Leader = Guid.NewGuid(), Member = Guid.NewGuid(), Outsider = Guid.NewGuid(), Admin = Guid.NewGuid();
    public readonly Guid CommitteeA = Guid.NewGuid(), CommitteeB = Guid.NewGuid(), Term = Guid.NewGuid();
    public readonly Guid SponsorLeader=Guid.NewGuid(),SponsorMember=Guid.NewGuid(),SponsorMember2=Guid.NewGuid(),MediaMember=Guid.NewGuid(),MediaOther=Guid.NewGuid(),MediaCommittee=Guid.NewGuid();
    public string Password { get; } = "Test!" + Guid.NewGuid().ToString("N");

    public async Task InitializeAsync()
    {
        var setting = Environment.GetEnvironmentVariable("SAUYMT_TEST_CONNECTION") ?? throw new InvalidOperationException("Set SAUYMT_TEST_CONNECTION to an isolated PostgreSQL connection with CREATE DATABASE permission. Integration tests never silently skip.");
        var cs = new NpgsqlConnectionStringBuilder(setting) { Database = "postgres" };
        adminConnection = cs.ConnectionString;
        await using (var admin = new NpgsqlConnection(adminConnection))
        {
            await admin.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE {databaseName}", admin); await command.ExecuteNonQueryAsync();
        }
        cs.Database = databaseName; ConnectionString = cs.ConnectionString;
        Factory = new TestFactory(ConnectionString);
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClubDbContext>();
        await db.Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var role in ClubRoles.All) DatabaseInitializer.Check(await roles.CreateAsync(new() { Name = role }));
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (id, name, role) in new[] { (Leader, "leader", ClubRoles.CommitteeLeader), (Member, "member", ClubRoles.Member), (Outsider, "outsider", ClubRoles.Member), (Admin, "admin", ClubRoles.SuperAdmin),(SponsorLeader,"sponsorleader",ClubRoles.CommitteeLeader),(SponsorMember,"sponsormember",ClubRoles.Member),(SponsorMember2,"sponsormember2",ClubRoles.Member),(MediaMember,"media",ClubRoles.Member),(MediaOther,"mediaother",ClubRoles.Member) })
        {
            var user = new ApplicationUser { Id = id, UserName = name + "@example.test", Email = name + "@example.test", EmailConfirmed = true, MustChangePassword = false, Profile = new() { Id = id, FirstName = name, LastName = "Test", StudentNumber = name } };
            DatabaseInitializer.Check(await users.CreateAsync(user, Password)); DatabaseInitializer.Check(await users.AddToRoleAsync(user, role));
        }
        db.Terms.Add(new() { Id = Term, Name = "2026–2027", StartsOn = new(2026, 9, 1), EndsOn = new(2027, 8, 31), IsActive = true });
        db.Committees.AddRange(new Committee { Id = CommitteeA, Name = "Committee A" }, new Committee { Id = CommitteeB, Name = "Committee B",IsSponsorship=true },new Committee{Id=MediaCommittee,Name="Media destination"});
        db.Memberships.AddRange(new CommitteeMembership { UserId = Leader, CommitteeId = CommitteeA, TermId = Term, IsLeader = true }, new CommitteeMembership { UserId = Member, CommitteeId = CommitteeA, TermId = Term }, new CommitteeMembership { UserId = Outsider, CommitteeId = CommitteeB, TermId = Term });
        db.Memberships.AddRange(new CommitteeMembership{UserId=SponsorLeader,CommitteeId=CommitteeB,TermId=Term,IsLeader=true},new CommitteeMembership{UserId=SponsorMember,CommitteeId=CommitteeB,TermId=Term},new CommitteeMembership{UserId=SponsorMember2,CommitteeId=CommitteeB,TermId=Term},new CommitteeMembership{UserId=MediaMember,CommitteeId=MediaCommittee,TermId=Term},new CommitteeMembership{UserId=MediaOther,CommitteeId=MediaCommittee,TermId=Term});
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null) await Factory.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        if (adminConnection.Length == 0) return;
        // Name is generated internally; only the fixture's own database may be dropped.
        if (!Regex.IsMatch(databaseName, "^sauymt_tests_[a-f0-9]{32}$")) throw new InvalidOperationException();
        await using var admin = new NpgsqlConnection(adminConnection); await admin.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)", admin); await command.ExecuteNonQueryAsync();
    }
    public ClubDbContext OpenDb() => new(new DbContextOptionsBuilder<ClubDbContext>().UseNpgsql(ConnectionString).Options);
    public IClubAccess Access(ClubDbContext db, Guid user, params string[] roles) => new ClubAccess(db, new TestUser(user, roles), Options.Create(new BoardOptions()));
    public ClubOperations Operations(ClubDbContext db, Guid? user = null) => new(db, Access(db, user ?? Leader), TimeProvider.System, new NoPush());
    public EventInput EventInput() => new() { Title = "Test event " + Guid.NewGuid(), CommitteeId = CommitteeA, TermId = Term, ResponsibleId = Leader, Location = "Room", StartsAt = new(2027, 2, 1, 13, 0, 0), EndsAt = new(2027, 2, 1, 15, 0, 0) };
    public WorkInput WorkInput() => new() { Title = "Test work " + Guid.NewGuid(), CommitteeId = CommitteeA, TermId = Term, AssigneeIds = [Member], DueAt = DateTime.Today.AddDays(2).AddHours(18) };
    public async Task<HttpClient> LoginAsync(string name)
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await TokenAsync(client, "/Account/Login");
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = name + "@example.test", ["Password"] = Password, ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); return client;
    }
    public static async Task<string> TokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "Antiforgery form token was absent."); return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
    private sealed class TestFactory(string connection) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Development").UseSetting("ConnectionStrings:Default", connection).UseSetting("DisableBackgroundJobs", "true").UseSetting("LoginRateLimit:Permits","200");
    }
    private sealed record TestUser(Guid Id, string[] Roles) : IUserContext
    {
        public Guid? UserId => Id;
        public bool IsInRole(string role) => Roles.Contains(role);
    }
    private sealed class NoPush : INotificationPush { public Task SendAsync(Guid userId, CancellationToken ct = default) => Task.CompletedTask; }
}
