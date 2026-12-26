using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Operations;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Infrastructure.Authorization;
using SAUYMT.Infrastructure.Files;
using SAUYMT.Infrastructure.Identity;
using SAUYMT.Infrastructure.Notifications;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Authorization;
using SAUYMT.Web.Notifications;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Application.Integration;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserContext, HttpUserContext>();
builder.Services.AddDbContext<ClubDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Default (PostgreSQL).")));
builder.Services.AddScoped<IClubDbContext>(sp => sp.GetRequiredService<ClubDbContext>());
builder.Services.AddScoped<ICompetitionDbContext>(sp => sp.GetRequiredService<ClubDbContext>());
builder.Services.AddScoped<IMediaDbContext>(sp => sp.GetRequiredService<ClubDbContext>());
builder.Services.AddScoped<CompetitionAccess>();
builder.Services.AddScoped<CompetitionOperations>();
builder.Services.AddScoped<CompetitionQueries>();
builder.Services.AddScoped<MediaAccess>();
builder.Services.AddScoped<MediaOperations>();
builder.Services.AddScoped<MediaQueries>();
builder.Services.AddScoped<IPhase3WorkflowHooks,Phase3WorkflowHooks>();
builder.Services.AddScoped<IPhase3CalendarFeed,Phase3CalendarFeed>();
builder.Services.AddSingleton(builder.Configuration.GetSection("Phase3Reminders").Get<Phase3ReminderOptions>()??new Phase3ReminderOptions());
builder.Services.AddScoped<Phase3ReminderProcessor>();
builder.Services.AddScoped<IPhase3SourceAccess,Phase3SourceAccess>();
builder.Services.AddScoped<Phase3DocumentAccess>();
builder.Services.AddScoped<Phase3WorkAccess>();
builder.Services.Configure<FileUploadOptions>(builder.Configuration.GetSection("FileUploads"));
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true; options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true; options.Password.RequireNonAlphanumeric = true;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5; options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<ClubDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "SAUYMT.Session"; options.Cookie.HttpOnly = true; options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.LoginPath = "/Account/Login"; options.AccessDeniedPath = "/Account/Denied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8); options.SlidingExpiration = true;
    options.Events.OnValidatePrincipal = async context =>
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal?.Identity?.IsAuthenticated != true) return;
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.GetUserAsync(context.Principal);
        if (user is null || !await context.HttpContext.RequestServices.GetRequiredService<ClubDbContext>().Members.AnyAsync(x => x.Id == user.Id && x.IsActive))
        { context.RejectPrincipal(); await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme); }
    };
});
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.Configure<BoardOptions>(builder.Configuration.GetSection("Authorization:Board"));
builder.Services.AddScoped<IClubAccess, ClubAccess>();
builder.Services.AddScoped<IAuthorizationHandler, CommitteeHandler>();
builder.Services.AddScoped<IAuthorizationHandler, BoardHandler>();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy("Board", p => p.RequireAuthenticatedUser().AddRequirements(new BoardRequirement()));
    options.AddPolicy("SuperAdmin", p => p.RequireRole("SuperAdmin"));
    options.AddPolicy("Committee.Read", p => p.AddRequirements(new CommitteeRequirement(false)));
    options.AddPolicy("Committee.Manage", p => p.AddRequirements(new CommitteeRequirement(true)));
});
builder.Services.AddControllersWithViews(o => { o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true; o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); o.Filters.Add<SAUYMT.Web.Filters.FriendlyExceptionFilter>(); });
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = Math.Clamp(builder.Configuration.GetValue<int?>("LoginRateLimit:Permits")??10,1,200), Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ClubOperations>();
builder.Services.AddScoped<SponsorshipAccess>();
builder.Services.AddScoped<SponsorshipQueries>();
builder.Services.AddScoped<SponsorDocumentAccess>();
builder.Services.AddScoped<SponsorshipOperations>();
builder.Services.AddScoped<IEventSponsorshipSync>(sp=>sp.GetRequiredService<SponsorshipOperations>());
builder.Services.AddScoped<DatabaseInitializer>();
builder.Services.AddScoped<SponsorshipSeeder>();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddSignalR();
builder.Services.AddScoped<INotificationPush, SignalRNotificationPush>();
builder.Services.AddScoped<ReminderProcessor>();
builder.Services.Configure<SponsorshipReminderOptions>(builder.Configuration.GetSection("SponsorshipReminders"));
builder.Services.AddScoped<SponsorshipReminderProcessor>();
if (!builder.Configuration.GetValue<bool>("DisableBackgroundJobs")) builder.Services.AddHostedService<ReminderWorker>();
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));
var app = builder.Build();
if(args.Contains("--seed-sponsorship"))
{
    using var scope=app.Services.CreateScope();await scope.ServiceProvider.GetRequiredService<SponsorshipSeeder>().SeedAsync(app.Environment.IsDevelopment());return;
}
if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<ClubDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Environment.IsDevelopment());
    return;
}
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    await next();
});
var culture = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions { DefaultRequestCulture = new(culture), SupportedCultures = [culture], SupportedUICultures = [culture] });
app.UseStaticFiles(); app.UseRouting(); app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        context.Response.Headers.CacheControl = "no-store";
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/Account") && !path.StartsWithSegments("/Home/Error"))
        {
            var user = await context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>().GetUserAsync(context.User);
            if (user?.MustChangePassword == true) { context.Response.Redirect("/Account/ChangePassword"); return; }
        }
    }
    await next();
});
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.MapHub<NotificationHub>("/hubs/notifications");
app.Run();

public partial class Program;
