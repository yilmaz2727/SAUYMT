using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;

namespace SAUYMT.Web.Helpers;

[HtmlTargetElement("a", Attributes = "club-manage")]
public sealed class ManageLinkTagHelper(IClubAccess access) : TagHelper
{
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.Attributes.RemoveAll("club-manage");
        if (!access.IsBoard && !await access.VisibleMemberships().AnyAsync(x => x.IsLeader && x.Committee.IsActive && !x.Term.IsArchived))
            output.SuppressOutput();
    }
}
