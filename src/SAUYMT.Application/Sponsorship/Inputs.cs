using System.ComponentModel.DataAnnotations;
using SAUYMT.Application.Common;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Application.Sponsorship;

public class EditInput { public Guid Id { get; set; } public Guid Version { get; set; } }
public sealed class CompanyInput : EditInput
{
    [Required,StringLength(180),Display(Name="Firma adı")] public string Name {get;set;}="";
    [StringLength(180),Display(Name="Sektör")] public string Sector {get;set;}="";
    [Url,StringLength(500),Display(Name="Web sitesi")] public string? Website {get;set;}
    [EmailAddress,Display(Name="Genel e-posta")] public string? Email {get;set;}
    [Phone,Display(Name="Genel telefon")] public string? Phone {get;set;}
    [Url,StringLength(500),Display(Name="LinkedIn")] public string? LinkedIn {get;set;}
    [StringLength(180),Display(Name="Şehir")] public string City {get;set;}="";
    [StringLength(2000),Display(Name="Adres")] public string Address {get;set;}="";
    [StringLength(4000),Display(Name="Açıklama")] public string Description {get;set;}="";
    [StringLength(2000),Display(Name="Potansiyel destekler")] public string PotentialSupport {get;set;}="";
    [StringLength(4000),Display(Name="Notlar")] public string Notes {get;set;}="";
    [Display(Name="Aktif")] public bool IsActive {get;set;}=true;
    [Display(Name="Sorumlu üyeler")] public List<Guid> UserIds {get;set;}=[];
}
public sealed class ContactInput : EditInput
{
    public Guid CompanyId {get;set;}
    [Required,StringLength(180),Display(Name="Ad soyad")] public string Name {get;set;}="";
    [StringLength(180),Display(Name="Departman")] public string Department {get;set;}="";
    [StringLength(180),Display(Name="Pozisyon")] public string Position {get;set;}="";
    [EmailAddress,Display(Name="E-posta")] public string? Email {get;set;}
    [Phone,Display(Name="Telefon")] public string? Phone {get;set;}
    [Url,StringLength(500),Display(Name="LinkedIn")] public string? LinkedIn {get;set;}
    [EnumDataType(typeof(ContactMethod)),Display(Name="İletişim tercihi")] public ContactMethod PreferredMethod {get;set;}
    [Display(Name="Birincil kişi")] public bool IsPrimary {get;set;}
    [Display(Name="Aktif")] public bool IsActive {get;set;}=true;
    [StringLength(4000),Display(Name="İletişim notları")] public string Notes {get;set;}="";
}
public sealed class RequestInput : EditInput
{
    public Guid? EventId {get;set;}
    public Guid? CompetitionTeamId {get;set;}
    public Guid OperationKey {get;set;}=Guid.NewGuid();
    [Required,StringLength(180),Display(Name="Talep başlığı")] public string Title {get;set;}="";
    [StringLength(4000),Display(Name="Açıklama")] public string Description {get;set;}="";
    [StringLength(4000),Display(Name="Sponsora sunulacak avantajlar")] public string Benefits {get;set;}="";
    [Display(Name="Son teslim · İstanbul")] public DateTime DueAt {get;set;}=ClubTime.Local(DateTimeOffset.UtcNow).AddDays(14);
    [Display(Name="Öncelik"),EnumDataType(typeof(Priority))] public Priority Priority {get;set;}
    [Display(Name="Kaynak için zorunlu ihtiyaç")] public bool IsRequired {get;set;}=true;
    [Display(Name="Destek türü"),EnumDataType(typeof(SupportKind))] public SupportKind Kind {get;set;}
    [Display(Name="Hedef tutar / miktar")] public decimal Target {get;set;}
    [Required,StringLength(40),Display(Name="Birim (kişi, adet…)")] public string Unit {get;set;}="adet";
    [Required,Display(Name="Para birimi")] public string Currency {get;set;}="TRY";
}
public sealed class RequestItemInput : EditInput
{
    public Guid RequestId {get;set;}
    [Display(Name="Destek türü"),EnumDataType(typeof(SupportKind))] public SupportKind Kind {get;set;}
    [Required,StringLength(250),Display(Name="Destek açıklaması")] public string Description {get;set;}="";
    [Display(Name="Hedef tutar / miktar")] public decimal Target {get;set;}
    [Required,StringLength(40),Display(Name="Birim")] public string Unit {get;set;}="adet";
    [Required,Display(Name="Para birimi")] public string Currency {get;set;}="TRY";
}
public sealed class OpportunityInput : EditInput
{
    [Display(Name="Firma")] public Guid CompanyId {get;set;}
    [Display(Name="Firma yetkilisi")] public Guid? ContactId {get;set;}
    [Display(Name="Akademik dönem")] public Guid TermId {get;set;}
    [Required,StringLength(180),Display(Name="Görüşme başlığı")] public string Title {get;set;}="";
    [Display(Name="Destek türü"),EnumDataType(typeof(SupportKind))] public SupportKind Kind {get;set;}
    [StringLength(4000),Display(Name="Firmadan beklentiler")] public string Expectations {get;set;}="";
    [StringLength(4000),Display(Name="Sunulan avantajlar")] public string Benefits {get;set;}="";
    [Range(typeof(decimal),"0","999999999999"),Display(Name="Talep edilen maddi destek")] public decimal RequestedCash {get;set;}
    [Range(typeof(decimal),"0","999999999999"),Display(Name="Teklif edilen maddi destek")] public decimal OfferedCash {get;set;}
    [Required,Display(Name="Para birimi")] public string Currency {get;set;}="TRY";
    [StringLength(4000),Display(Name="Talep edilen ayni destek")] public string RequestedInKind {get;set;}="";
    [StringLength(4000),Display(Name="Teklif edilen ayni destek")] public string OfferedInKind {get;set;}="";
    [StringLength(4000),Display(Name="Anlaşılan ayni destek")] public string AgreedInKind {get;set;}="";
    [Display(Name="Bir sonraki iletişim · İstanbul")] public DateTime? NextContactAt {get;set;}
    [Display(Name="Teklif son teslim · İstanbul")] public DateTime? OfferDueAt {get;set;}
    [Display(Name="Tahmini sonuçlanma · İstanbul")] public DateTime? ExpectedCloseAt {get;set;}
    [Display(Name="Öncelik"),EnumDataType(typeof(Priority))] public Priority Priority {get;set;}
    [StringLength(4000),Display(Name="Notlar")] public string Notes {get;set;}="";
    [Display(Name="Sorumlular")] public List<Guid> UserIds {get;set;}=[];
    [Display(Name="İlgili etkinlikler")] public List<Guid> EventIds {get;set;}=[];
    [Display(Name="İlgili talepler")] public List<Guid> RequestIds {get;set;}=[];
    [Display(Name="Değişiklik incelemesi tamamlandı")] public bool ReviewAcknowledged {get;set;}
}
public sealed class InteractionInput
{
    public Guid OpportunityId {get;set;}
    public Guid Version {get;set;}
    [Display(Name="Firma yetkilisi")] public Guid? ContactId {get;set;}
    [Display(Name="İletişim yöntemi"),EnumDataType(typeof(ContactMethod))] public ContactMethod Method {get;set;}
    [Display(Name="İletişim tarihi · İstanbul")] public DateTime OccurredAt {get;set;}=ClubTime.Local(DateTimeOffset.UtcNow);
    [Required,StringLength(4000),Display(Name="Görüşme özeti")] public string Summary {get;set;}="";
    [StringLength(4000),Display(Name="Firma yanıtı")] public string Response {get;set;}="";
    [StringLength(4000),Display(Name="Alınan kararlar")] public string Decisions {get;set;}="";
    [StringLength(4000),Display(Name="Sonraki aksiyon")] public string NextAction {get;set;}="";
    [Display(Name="Sonraki iletişim · İstanbul")] public DateTime? NextContactAt {get;set;}
}
public sealed class AgreementItemInput
{
    public Guid AgreementId {get;set;}
    public Guid Version {get;set;}
    [Display(Name="Destek türü"),EnumDataType(typeof(SupportKind))] public SupportKind Kind {get;set;}
    [Required,StringLength(250),Display(Name="Açıklama")] public string Description {get;set;}="";
    [Display(Name="Taahhüt edilen tutar / miktar")] public decimal Committed {get;set;}
    [Required,StringLength(40),Display(Name="Birim")] public string Unit {get;set;}="adet";
    [Required,Display(Name="Para birimi")] public string Currency {get;set;}="TRY";
    [Display(Name="Beklenen teslim · İstanbul")] public DateTime ExpectedAt {get;set;}=ClubTime.Local(DateTimeOffset.UtcNow).AddDays(14);
}
public sealed class DeliveryInput
{
    public Guid ItemId {get;set;}
    public Guid Version {get;set;}
    public Guid OperationKey {get;set;}=Guid.NewGuid();
    [Display(Name="Bu teslimin miktarı / tutarı")] public decimal Value {get;set;}
    [Display(Name="Gerçek teslim · İstanbul")] public DateTime DeliveredAt {get;set;}=ClubTime.Local(DateTimeOffset.UtcNow);
    [StringLength(4000),Display(Name="Teslim notu")] public string Notes {get;set;}="";
}
public sealed class SponsorTaskInput
{
    public Guid? RequestId {get;set;}
    public Guid? OpportunityId {get;set;}
    public Guid? AgreementId {get;set;}
    public Guid OperationKey {get;set;}=Guid.NewGuid();
    [Required,StringLength(180),Display(Name="Görev / yükümlülük")] public string Title {get;set;}="";
    [StringLength(4000),Display(Name="Açıklama")] public string Description {get;set;}="";
    [Display(Name="Sorumlu komite")] public Guid CommitteeId {get;set;}
    [Display(Name="Sorumlu üye")] public Guid UserId {get;set;}
    [Display(Name="Son teslim · İstanbul")] public DateTime DueAt {get;set;}=ClubTime.Local(DateTimeOffset.UtcNow).AddDays(7);
    [StringLength(4000),Display(Name="Tamamlanma kanıtı / notu")] public string Evidence {get;set;}="";
}
