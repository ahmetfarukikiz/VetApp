using VetApp.Enums;

namespace VetApp.Helpers;

public static class AppointmentStatusHelper
{
    public static string GetLabel(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Onay Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string GetBadgeCss(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "text-bg-warning text-dark",
        AppointmentStatus.Approved => "text-bg-primary",
        AppointmentStatus.Completed => "text-bg-success",
        AppointmentStatus.Rejected => "text-bg-danger",
        AppointmentStatus.Cancelled => "text-bg-secondary",
        _ => "text-bg-light"
    };

    public static bool IsActive(AppointmentStatus status) =>
        status == AppointmentStatus.Pending || status == AppointmentStatus.Approved;
}
