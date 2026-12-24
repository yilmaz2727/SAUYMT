using SAUYMT.Domain.Common;

namespace SAUYMT.Domain.Sponsorship;

public static class SponsorshipRules
{
    public static bool IsApproved(AgreementStatus status) => status is AgreementStatus.Approved or AgreementStatus.AwaitingDelivery or AgreementStatus.Partial or AgreementStatus.Delivered;
    public static void ValidateTransition(OpportunityStatus from, OpportunityStatus to, string? explanation)
    {
        if (!Enum.IsDefined(to) || from is OpportunityStatus.Won or OpportunityStatus.Lost or OpportunityStatus.Closed || to == OpportunityStatus.Won)
            throw new BusinessRuleException("Bu durum geçişi yapılamaz. Anlaşma durumu yönetim onayıyla güncellenir.");
        if (to == OpportunityStatus.Lost && string.IsNullOrWhiteSpace(explanation)) throw new BusinessRuleException("Olumsuz sonuçlanma nedeni gereklidir.");
        if (to is not OpportunityStatus.Lost and not OpportunityStatus.Closed && (int)to != (int)from + 1)
            throw new BusinessRuleException("Görüşmeyi sıradaki aşamaya taşıyın veya gerekçesiyle sonlandırın.");
    }
    public static void Positive(decimal value) { if(value <= 0 || value > 999999999999m || decimal.Round(value,2) != value) throw new BusinessRuleException("Miktar pozitif ve en fazla iki ondalıklı olmalıdır."); }
    public static void Currency(string currency) { if(currency is not "TRY" and not "USD" and not "EUR" and not "GBP") throw new BusinessRuleException("Desteklenen para birimleri: TRY, USD, EUR, GBP."); }
    public static AgreementStatus DeliveryStatus(IEnumerable<(decimal Committed, decimal Received)> lines)
    {
        var values = lines.ToArray();
        if(values.Length == 0 || values.All(x=>x.Received==0)) return AgreementStatus.AwaitingDelivery;
        return values.All(x=>x.Received>=x.Committed) ? AgreementStatus.Delivered : AgreementStatus.Partial;
    }
}
