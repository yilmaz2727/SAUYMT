using Microsoft.AspNetCore.Identity;
using SAUYMT.Domain.Membership;

namespace SAUYMT.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public bool MustChangePassword { get; set; } = true;
    public MemberProfile Profile { get; set; } = null!;
}

public sealed class ApplicationRole : IdentityRole<Guid>;
