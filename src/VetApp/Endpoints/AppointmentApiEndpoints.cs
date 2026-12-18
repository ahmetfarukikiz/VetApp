using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using VetApp.Enums;
using VetApp.Models.Dtos;
using VetApp.Services;

namespace VetApp.Endpoints;

public static class AppointmentApiEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentApiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/appointments")
            .WithTags("Appointments");

        group.MapGet("/available-slots", async Task<Results<Ok<AvailableSlotsResponseDto>, BadRequest<ApiErrorResponse>>> (
            AppointmentService appointmentService,
            int serviceId,
            DateOnly date,
            int? vetId = null) =>
        {
            if (serviceId <= 0)
                return TypedResults.BadRequest(new ApiErrorResponse("Geçerli bir hizmet seçilmelidir."));

            var result = await appointmentService.GetAvailableSlotsReportAsync(serviceId, date, vetId);
            if (!result.Succeeded)
                return TypedResults.BadRequest(new ApiErrorResponse(result.ErrorMessage!));

            return TypedResults.Ok(result.Data!);
        })
        .RequireAuthorization()
        .WithName("GetAvailableAppointmentSlots")
        .WithSummary("Seçilen hizmet ve tarih için uygun veteriner ve boş saat dilimlerini döner")
        .WithDescription("Klinik çalışma saatleri, veteriner müsaitliği, hizmet süresi ve mevcut randevu çakışmalarını dikkate alarak uygun zaman aralıklarını hesaplar.");

        group.MapPost("/", async Task<Results<Created<CreatedAppointmentDto>, BadRequest<ApiErrorResponse>, UnauthorizedHttpResult>> (
            CreateAppointmentApiRequest request,
            ClaimsPrincipal user,
            AppointmentService appointmentService) =>
        {
            var ownerId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(ownerId))
                return TypedResults.Unauthorized();

            var rawStartTime = request.StartTime?.Trim();
            string[] supportedTimeFormats = ["HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss"];
            if (string.IsNullOrEmpty(rawStartTime) ||
                !TimeOnly.TryParseExact(rawStartTime, supportedTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStartTime))
            {
                return TypedResults.BadRequest(new ApiErrorResponse("Başlangıç saati geçersiz. Örnek format: 11:00 veya 11:00:00."));
            }

            var result = await appointmentService.CreateAppointmentAsync(
                ownerId,
                request.PetId,
                request.ServiceId,
                request.VeterinarianProfileId,
                request.AppointmentDate,
                parsedStartTime,
                request.OwnerNotes);

            if (!result.Succeeded)
                return TypedResults.BadRequest(new ApiErrorResponse(result.ErrorMessage!));

            var created = await appointmentService.GetCreatedAppointmentDtoAsync(result.Data);
            if (created is null)
                return TypedResults.BadRequest(new ApiErrorResponse("Randevu oluşturuldu ancak kayıt bilgisi okunamadı."));

            return TypedResults.Created($"/Appointments/Details/{created.Id}", created);
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Member))
        .WithName("CreateAppointmentApi")
        .WithSummary("Oturum açmış üye adına Onay Bekliyor durumunda yeni randevu oluşturur")
        .WithDescription("Hayvan sahipliği, tür–hizmet uyumu, klinik saatleri, veteriner müsaitliği ve çakışma kurallarını sunucu tarafında doğrular.");

        return app;
    }
}
