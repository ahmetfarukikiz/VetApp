using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using VetApp.Enums;
using VetApp.Models.Dtos;
using VetApp.Services;

namespace VetApp.Endpoints;

public static class PetApiEndpoints
{
    public static IEndpointRouteBuilder MapPetApiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/pets")
            .WithTags("Pets & Vaccinations");

        group.MapGet("/{petId:int}/vaccinations", async Task<Results<Ok<PetVaccinationReportDto>, NotFound<ApiErrorResponse>, ForbidHttpResult, UnauthorizedHttpResult>> (
            int petId,
            ClaimsPrincipal user,
            VaccinationService vaccinationService) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return TypedResults.Unauthorized();

            var canViewAllPets = user.IsInRole(Roles.Veterinarian) || user.IsInRole(Roles.Admin);
            var (outcome, report) = await vaccinationService.GetPetVaccinationReportForApiAsync(petId, userId, canViewAllPets);

            return outcome switch
            {
                PetVaccinationAccessOutcome.Found => TypedResults.Ok(report!),
                PetVaccinationAccessOutcome.Forbidden => TypedResults.Forbid(),
                _ => TypedResults.NotFound(new ApiErrorResponse("Evcil hayvan kaydı bulunamadı."))
            };
        })
        .RequireAuthorization()
        .WithName("GetPetVaccinations")
        .WithSummary("Evcil hayvanın geçmiş, yaklaşan ve süresi geçmiş aşı takvimini döner")
        .WithDescription("Üyeler yalnızca kendi hayvanlarının aşılarını görebilir (başka üyenin hayvanı için 403 Forbidden döner).");

        return app;
    }
}
