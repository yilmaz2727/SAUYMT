using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Operations;

namespace SAUYMT.Web.Controllers;

public sealed class DocumentsController(ClubDbContext db, IFileStorage storage,SponsorDocumentAccess documentAccess) : Controller
{
    [HttpPost, RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid? workItemId, IFormFile? file, CancellationToken ct,Guid? companyId=null,Guid? sponsorshipRequestId=null,Guid? sponsorshipOpportunityId=null,Guid? sponsorshipAgreementId=null,Guid? sponsorshipInteractionId=null,Guid? sponsorshipDeliveryId=null,Guid? sponsorObligationId=null)
    {
        var document=new Document{WorkItemId=workItemId,CompanyId=companyId,SponsorshipRequestId=sponsorshipRequestId,SponsorshipOpportunityId=sponsorshipOpportunityId,SponsorshipAgreementId=sponsorshipAgreementId,SponsorshipInteractionId=sponsorshipInteractionId,SponsorshipDeliveryId=sponsorshipDeliveryId,SponsorObligationId=sponsorObligationId};
        var target=await documentAccess.RequireAsync(document,true,ct);
        if (file is null || file.Length is <= 0 or > 10 * 1024 * 1024) throw new BusinessRuleException("1 bayt–10 MB arası PDF, PNG veya JPG yükleyin.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant(); if (extension == ".jpeg") extension = ".jpg";
        var types = new Dictionary<string, string> { [".pdf"] = "application/pdf", [".png"] = "image/png", [".jpg"] = "image/jpeg" };
        if (!types.TryGetValue(extension, out var mime) || file.ContentType != mime) throw new BusinessRuleException("Dosya uzantısı ve içerik türü uygun değil.");
        await using var stream = file.OpenReadStream();
        var header = new byte[8]; var read = await stream.ReadAsync(header, ct); stream.Position = 0;
        var valid = extension switch { ".pdf" => read >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8), ".png" => read >= 8 && header.AsSpan().SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), ".jpg" => read >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255, _ => false };
        if (!valid) throw new BusinessRuleException("Dosya içeriği belirtilen türle uyuşmuyor.");
        var name = Path.GetFileName(file.FileName);
        if (name.Length > 200 || name.Any(char.IsControl)) throw new BusinessRuleException("Dosya adı uygun değil.");
        var key = await storage.StoreAsync(stream, extension, ct);
        try { document.OriginalName=name;document.StorageKey=key;document.ContentType=mime;document.Size=file.Length;db.Documents.Add(document); await db.SaveChangesAsync(ct); }
        catch { await storage.DeleteAsync(key, CancellationToken.None); throw; }
        return target.Action=="Work"?RedirectToAction("Details","Work",new{id=target.Id}):RedirectToAction(target.Action,"Sponsorship",new{id=target.Id});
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
