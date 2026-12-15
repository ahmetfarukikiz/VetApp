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
        AppointmentStatus.NoShow => "Gelmedi",
        _ => status.ToString()
    };

    public static string GetBadgeCss(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "text-bg-warning text-dark",
        AppointmentStatus.Approved => "text-bg-primary",
        AppointmentStatus.Completed => "text-bg-success",
        AppointmentStatus.Rejected => "text-bg-danger",
        AppointmentStatus.Cancelled => "text-bg-secondary",
        AppointmentStatus.NoShow => "text-bg-dark",
        _ => "text-bg-light"
    };

    public static bool IsActiveStatus(AppointmentStatus status) =>
        status == AppointmentStatus.Pending || status == AppointmentStatus.Approved;

    public static bool HasStarted(DateOnly appointmentDate, TimeOnly startTime, DateOnly today, TimeOnly currentTime) =>
        appointmentDate < today || (appointmentDate == today && startTime <= currentTime);

    public static bool HasEnded(DateOnly appointmentDate, TimeOnly endTime, DateOnly today, TimeOnly currentTime) =>
        appointmentDate < today || (appointmentDate == today && endTime <= currentTime);

    public static bool IsUpcomingOrInProgress(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly endTime,
        DateOnly today,
        TimeOnly currentTime) =>
        IsActiveStatus(status) && !HasEnded(appointmentDate, endTime, today, currentTime);

    public static bool IsInProgress(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly today,
        TimeOnly currentTime) =>
        status == AppointmentStatus.Approved
        && appointmentDate == today
        && startTime <= currentTime
        && endTime > currentTime;

    public static bool CanMemberCancel(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly startTime,
        DateOnly today,
        TimeOnly currentTime) =>
        IsActiveStatus(status) && !HasStarted(appointmentDate, startTime, today, currentTime);

    public static bool CanVetComplete(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly startTime,
        DateOnly today,
        TimeOnly currentTime) =>
        status == AppointmentStatus.Approved && HasStarted(appointmentDate, startTime, today, currentTime);

    public static bool CanVetMarkNoShow(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly endTime,
        DateOnly today,
        TimeOnly currentTime) =>
        status == AppointmentStatus.Approved && HasEnded(appointmentDate, endTime, today, currentTime);

    public static bool IsAwaitingOutcome(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly endTime,
        DateOnly today,
        TimeOnly currentTime) =>
        status == AppointmentStatus.Approved && HasEnded(appointmentDate, endTime, today, currentTime);

    public static string GetDisplayLabel(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly today,
        TimeOnly currentTime)
    {
        if (IsAwaitingOutcome(status, appointmentDate, endTime, today, currentTime))
            return "Sonuçlandırılmayı Bekliyor";

        if (status == AppointmentStatus.Pending && HasStarted(appointmentDate, startTime, today, currentTime))
            return "Süresi Doldu";

        if (IsInProgress(status, appointmentDate, startTime, endTime, today, currentTime))
            return "Devam Ediyor";

        return GetLabel(status);
    }

    public static string GetDisplayBadgeCss(
        AppointmentStatus status,
        DateOnly appointmentDate,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly today,
        TimeOnly currentTime)
    {
        if (IsAwaitingOutcome(status, appointmentDate, endTime, today, currentTime))
            return "bg-warning-subtle text-dark border border-warning";

        if (status == AppointmentStatus.Pending && HasStarted(appointmentDate, startTime, today, currentTime))
            return "text-bg-secondary";

        if (IsInProgress(status, appointmentDate, startTime, endTime, today, currentTime))
            return "text-bg-info text-dark";

        return GetBadgeCss(status);
    }
}
