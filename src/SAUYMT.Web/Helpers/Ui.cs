using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SAUYMT.Web.Helpers;

public static class Ui
{
    public static string Label(this Enum value) => value.GetType().GetMember(value.ToString()).FirstOrDefault()?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
    public static string Date(DateTimeOffset value) => Application.Common.ClubTime.Local(value).ToString("dd MMM yyyy · HH:mm");
    public static string StatusClass(Enum value) => value.ToString() switch { "Completed" or "Ready" => "success", "Blocked" or "Critical" or "Cancelled" => "danger", "InProgress" or "Preparing" => "primary", "PendingApproval" or "InReview" or "High" => "warning", _ => "neutral" };
}
