using SAUYMT.Domain.Common;

namespace SAUYMT.Domain.Membership;

public sealed class MemberProfile : Entity
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string StudentNumber { get; set; } = "";
    public string Department { get; set; } = "";
    public int Year { get; set; }
    public string ClubTitle { get; set; } = "Üye";
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;
    public string FullName => $"{FirstName} {LastName}";
}

public sealed class AcademicTerm : Entity
{
    public string Name { get; set; } = "";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public bool IsActive { get; set; }
    public bool IsArchived { get; set; }
}

public sealed class Committee : Entity
{
    public bool IsSponsorship { get; set; }
    public bool IsCompetition { get; set; }
    public bool IsMedia { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Color { get; set; } = "#137c66";
    public bool IsActive { get; set; } = true;
}

public sealed class CommitteeMembership : Entity
{
    public Guid CommitteeId { get; set; }
    public Committee Committee { get; set; } = null!;
    public Guid TermId { get; set; }
    public AcademicTerm Term { get; set; } = null!;
    public Guid UserId { get; set; }
    public MemberProfile User { get; set; } = null!;
    public bool IsLeader { get; set; }
}

public static class ClubRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string President = "President";
    public const string VicePresident = "VicePresident";
    public const string CommitteeLeader = "CommitteeLeader";
    public const string Member = "Member";
    public static readonly string[] All = [SuperAdmin, President, VicePresident, CommitteeLeader, Member];
}
