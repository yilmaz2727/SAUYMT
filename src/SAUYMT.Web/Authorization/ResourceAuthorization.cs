using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SAUYMT.Application.Abstractions;

namespace SAUYMT.Web.Authorization;

public sealed class HttpUserContext(IHttpContextAccessor accessor) : IUserContext
{
    public Guid? UserId => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public bool IsInRole(string role) => accessor.HttpContext?.User.IsInRole(role) == true;
}

public sealed record CommitteeResource(Guid CommitteeId, Guid TermId);
public sealed record CommitteeRequirement(bool Manage) : IAuthorizationRequirement;
public sealed class CommitteeHandler(IClubAccess access) : AuthorizationHandler<CommitteeRequirement, CommitteeResource>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CommitteeRequirement requirement, CommitteeResource resource)
    {
        if (await access.CanAccessAsync(resource.CommitteeId, resource.TermId, requirement.Manage)) context.Succeed(requirement);
    }
}

public sealed class BoardRequirement : IAuthorizationRequirement;
public sealed class BoardHandler(IClubAccess access) : AuthorizationHandler<BoardRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, BoardRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true && access.IsBoard) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
