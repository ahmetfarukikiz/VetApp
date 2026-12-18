namespace VetApp.Models.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public string ClinicName { get; set; } = string.Empty;
    public int ActiveServiceCount { get; set; }
    public int PassiveServiceCount { get; set; }
    public int ActiveVeterinarianCount { get; set; }
    public int ActiveMemberCount { get; set; }
    public int PendingAppointmentCount { get; set; }

    public RevenueReportViewModel RevenueReport { get; set; } = new();
}
