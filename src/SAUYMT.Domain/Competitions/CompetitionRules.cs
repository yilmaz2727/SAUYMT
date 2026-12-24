using SAUYMT.Domain.Common;

namespace SAUYMT.Domain.Competitions;

public static class CompetitionRules
{
    public static readonly string[] ChecklistDefaults=["Yarışma şartnamesi incelendi","Takım oluşturuldu","Takım rolleri belirlendi","Proje fikri kesinleştirildi","Başvuru belgeleri hazırlandı","Başvuru gönderildi","GitHub repository oluşturuldu","Prototip hazırlandı","Testler tamamlandı","Sunum hazırlandı","Demo videosu hazırlandı","Final teslimi gerçekleştirildi","Yarışma sonrası rapor hazırlandı"];
    public static void ValidateDates(DateTimeOffset? opens,DateTimeOffset? deadline,DateTimeOffset? starts,DateTimeOffset? ends,DateTimeOffset? result)
    {
        if(opens.HasValue&&deadline.HasValue&&deadline<opens)throw new BusinessRuleException("Son başvuru tarihi başlangıçtan önce olamaz.");
        if(starts.HasValue&&ends.HasValue&&ends<starts)throw new BusinessRuleException("Bitiş tarihi başlangıçtan önce olamaz.");
        if(result.HasValue&&ends.HasValue&&result<ends)throw new BusinessRuleException("Sonuç tarihi yarışma bitişinden önce olamaz.");
    }
    public static void ValidateSize(int minimum,int maximum) { if(minimum<1||maximum<minimum||maximum>100)throw new BusinessRuleException("Takım sınırları 1–100 arasında ve tutarlı olmalıdır."); }
    public static void RequireCapacity(int active,int maximum) { if(active>=maximum)throw new BusinessRuleException("Takım üye sınırına ulaştı."); }
    public static bool CanTransition(TeamRegistrationStatus from,TeamRegistrationStatus to)
    {
        if(from==to)return true;
        if(from is TeamRegistrationStatus.Withdrawn or TeamRegistrationStatus.Eliminated or TeamRegistrationStatus.Completed)return false;
        if(to==TeamRegistrationStatus.Withdrawn)return true;
        if(to==TeamRegistrationStatus.Eliminated)return from>=TeamRegistrationStatus.Submitted;
        return from switch { TeamRegistrationStatus.Forming=>to==TeamRegistrationStatus.Idea, TeamRegistrationStatus.Idea=>to==TeamRegistrationStatus.Preparing, TeamRegistrationStatus.Preparing=>to==TeamRegistrationStatus.Complete, TeamRegistrationStatus.Complete=>to is TeamRegistrationStatus.Preparing or TeamRegistrationStatus.Submitted, TeamRegistrationStatus.Submitted=>to==TeamRegistrationStatus.Waiting, TeamRegistrationStatus.Waiting=>to==TeamRegistrationStatus.Accepted, TeamRegistrationStatus.Accepted=>to is TeamRegistrationStatus.PreliminaryPassed or TeamRegistrationStatus.Finalist or TeamRegistrationStatus.Completed, TeamRegistrationStatus.PreliminaryPassed=>to is TeamRegistrationStatus.Finalist or TeamRegistrationStatus.Completed, TeamRegistrationStatus.Finalist=>to==TeamRegistrationStatus.Completed, _=>false };
    }
}