using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;

namespace SAUYMT.Web.Models;

public sealed record DocumentSection(string ParentName,Guid ParentId,List<Document> Documents,bool CanUpload);
public sealed record SponsorMove(Guid Id,Guid Version,OpportunityStatus Status,string? Explanation);
public sealed record SponsorPage(int Page,int Count,int Total,SAUYMT.Application.Sponsorship.SponsorshipFilter Filter);
