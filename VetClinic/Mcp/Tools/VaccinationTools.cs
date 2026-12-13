using Microsoft.AspNetCore.Identity;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Services;

namespace VetClinic.Mcp.Tools
{
    [McpServerToolType]
    public class VaccinationTools
    {
        private readonly VaccinationService _vaccinationService;
        private readonly PetService _petService;
        private readonly UserManager<User> _userManager;

        public VaccinationTools(
            VaccinationService vaccinationService,
            PetService petService,
            UserManager<User> userManager)
        {
            _vaccinationService = vaccinationService;
            _petService = petService;
            _userManager = userManager;
        }

        [McpServerTool(
            Name = "get_vaccination_schedule",
            ReadOnly = true,
            UseStructuredContent = true)]
        [Description(
            "Retrieves the vaccination history and upcoming or overdue vaccine " +
            "doses for a pet belonging to the authenticated owner.")]
        public async Task<VaccinationOverviewDto> GetVaccinationScheduleAsync(
            ClaimsPrincipal user,
            [Description("The name of the pet, for example Pamuk.")]
            string petName,
            [Description("The pet ID, only needed when multiple pets share the same name.")]
            int? petId = null)
        {
            // Resolve the owner's identity from the authenticated MCP request.
            var ownerId = _userManager.GetUserId(user);

            if (ownerId is null)
            {
                throw new McpException("Authentication is required.");
            }

            if (string.IsNullOrWhiteSpace(petName))
            {
                throw new McpException("The pet name is required.");
            }

            // Search exclusively among the authenticated owner's active pets.
            var pets = await _petService.ListForOwnerAsync(ownerId);

            var matchingPets = pets
                .Where(p => string.Equals(
                    p.Name,
                    petName.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (petId.HasValue)
            {
                matchingPets = matchingPets
                    .Where(p => p.Id == petId.Value)
                    .ToList();
            }

            if (matchingPets.Count == 0)
            {
                throw new McpException(
                    "No pet with the specified name was found.");
            }

            // Avoid selecting the wrong pet when names are duplicated.
            if (matchingPets.Count > 1)
            {
                var options = string.Join(", ",
                    matchingPets.Select(p =>
                        $"{p.Name} ({p.SpeciesName}, ID: {p.Id})"));

                throw new McpException(
                    $"Multiple pets were found: {options}. " +
                    "Specify the pet ID to identify the correct pet.");
            }

            var pet = matchingPets[0];

            var history = await _vaccinationService
                .GetHistoryForOwnerAsync(pet.Id, ownerId);

            if (history is null)
            {
                throw new McpException("Pet not found.");
            }

            // Reuse the existing vaccination schedule business rules.
            var schedule = VaccinationService.BuildSchedule(history);

            return new VaccinationOverviewDto(history, schedule);
        }
    }
}