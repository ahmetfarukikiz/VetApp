using Microsoft.AspNetCore.Http.HttpResults;
using VetApp.Models.Dtos;
using VetApp.Services;

namespace VetApp.Endpoints;

public static class VetEndpoints
{
    public static IEndpointRouteBuilder MapVetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/vets")
            .WithTags("Veterinarians");

        group.MapGet("/", async Task<Ok<List<VetApiItemDto>>> (
            PublicVetService vetService,
            string? search = null,
            int? specialtyId = null,
            int? serviceId = null,
            DayOfWeek? dayOfWeek = null,
            TimeOnly? time = null) =>
        {
            var vets = await vetService.SearchVetsAsync(search, specialtyId, serviceId, dayOfWeek, time);

            var dtos = vets
                .Select(v => new VetApiItemDto(
                    v.ProfileId,
                    v.FullName,
                    v.Bio,
                    v.Specialties,
                    v.ServiceNames,
                    v.WorkingDays
                        .Select(d => new VetWorkingDayDto(
                            d.DayOfWeek,
                            d.DayName,
                            d.StartTime.ToString("HH:mm"),
                            d.EndTime.ToString("HH:mm")))
                        .ToList()))
                .ToList();

            return TypedResults.Ok(dtos);
        })
        .AllowAnonymous()
        .WithName("GetVeterinarians")
        .WithSummary("Aktif veteriner hekimleri filtreleyerek listeler")
        .WithDescription("Ad, uzmanlık alanı, hizmet, çalışma günü ve saat parametreleriyle LINQ üzerinden veteriner araması yapar.");

        return app;
    }
}
