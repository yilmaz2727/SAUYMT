using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Operations;
using SAUYMT.Application.Integration;
using Microsoft.Extensions.Options;
using SAUYMT.Domain.Media;

namespace SAUYMT.Web.Controllers;

public sealed class DocumentsController(ClubDbContext db, IFileStorage storage,Phase3DocumentAccess documentAccess,IOptions<FileUploadOptions> uploadOptions) : Controller
{
    [HttpPost, RequestSizeLimit(101 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit=101 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid? workItemId, IFormFile? file, CancellationToken ct,Guid? companyId=null,Guid? sponsorshipRequestId=null,Guid? sponsorshipOpportunityId=null,Guid? sponsorshipAgreementId=null,Guid? sponsorshipInteractionId=null,Guid? sponsorshipDeliveryId=null,Guid? sponsorObligationId=null,Guid? competitionId=null,Guid? competitionTeamId=null,Guid? mediaRequestId=null,Guid? mediaContentVersionId=null,Guid? mediaAlbumItemId=null)
    {
        var document=new Document{WorkItemId=workItemId,CompanyId=companyId,SponsorshipRequestId=sponsorshipRequestId,SponsorshipOpportunityId=sponsorshipOpportunityId,SponsorshipAgreementId=sponsorshipAgreementId,SponsorshipInteractionId=sponsorshipInteractionId,SponsorshipDeliveryId=sponsorshipDeliveryId,SponsorObligationId=sponsorObligationId,CompetitionId=competitionId,CompetitionTeamId=competitionTeamId,MediaRequestId=mediaRequestId,MediaContentVersionId=mediaContentVersionId,MediaAlbumItemId=mediaAlbumItemId};
        var target=await documentAccess.RequireAsync(document,true,ct);
        if (file is null || file.Length <= 0) throw new BusinessRuleException("Bir dosya seçin.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant(); if (extension == ".jpeg") extension = ".jpg";
        var types = new Dictionary<string, string> { [".pdf"] = "application/pdf", [".png"] = "image/png", [".jpg"] = "image/jpeg" };
        if(mediaAlbumItemId is {} albumItemId)
        {
            var item=await db.MediaAlbumItems.SingleAsync(x=>x.Id==albumItemId,ct);
            if(item.Kind==AlbumMediaKind.Video){types.Clear();types[".mp4"]="video/mp4";types[".webm"]="video/webm";}
            else types.Remove(".pdf");
        }
        var limit=extension is ".mp4" or ".webm"?uploadOptions.Value.VideoLimit:10L*1024*1024;
        if(file.Length>limit)throw new BusinessRuleException($"Dosya en fazla {limit/1024/1024} MB olabilir.");
        if (!types.TryGetValue(extension, out var mime) || file.ContentType != mime) throw new BusinessRuleException("Dosya uzantısı ve içerik türü uygun değil.");
        await using var stream = file.OpenReadStream();
        var header = new byte[16]; var read = await stream.ReadAsync(header, ct); stream.Position = 0;
        var valid = extension switch { ".pdf" => read >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8), ".png" => read >= 8 && header.AsSpan(0,8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), ".jpg" => read >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255, ".mp4"=>read>=12&&header.AsSpan(4,4).SequenceEqual("ftyp"u8), ".webm"=>read>=4&&header.AsSpan(0,4).SequenceEqual(new byte[]{0x1a,0x45,0xdf,0xa3}), _ => false };
        if (!valid) throw new BusinessRuleException("Dosya içeriği belirtilen türle uyuşmuyor.");
        var name = Path.GetFileName(file.FileName);
        if (name.Length > 200 || name.Any(char.IsControl)) throw new BusinessRuleException("Dosya adı uygun değil.");
        var key = await storage.StoreAsync(stream, extension, ct);
        try { document.OriginalName=name;document.StorageKey=key;document.ContentType=mime;document.Size=file.Length;db.Documents.Add(document); await db.SaveChangesAsync(ct); }
        catch { await storage.DeleteAsync(key, CancellationToken.None); throw; }
        return RedirectToAction(target.Action,target.Controller,new{id=target.Id});
    }
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var doc = await db.Documents.Include(x => x.WorkItem).SingleOrDefaultAsync(x => x.Id == id, ct); if (doc is null) return NotFound();
        await documentAccess.RequireAsync(doc,false,ct);
        return File(await storage.OpenAsync(doc.StorageKey, ct), "application/octet-stream", doc.OriginalName);
    }
    public async Task<IActionResult> Image(Guid id,CancellationToken ct)
    {
        var doc=await db.Documents.SingleOrDefaultAsync(x=>x.Id==id,ct);if(doc==null)return NotFound();await documentAccess.RequireAsync(doc,false,ct);
        if(doc.ContentType is not "image/png" and not "image/jpeg")return BadRequest();return File(await storage.OpenAsync(doc.StorageKey,ct),doc.ContentType);
    }
}
