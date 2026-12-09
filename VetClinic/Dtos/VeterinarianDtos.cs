namespace VetClinic.Dtos
{
    public record CreateVeterinarianDto(
        string Name,
        string Email,
        string Password,
        string? PhoneNumber,
        string LicenseNumber,
        List<int> SpecialtyIds,
        List<int> ClinicServiceIds
    );

    public record SpecialtyOptionDto(int Id, string Name);
    public record ClinicServiceOptionDto(int Id, string Name, bool IsActive);

    public record VeterinarianDetailsDto(
        string Name,
        string Email,
        string LicenseNumber,
        string? PhoneNumber,
        IReadOnlyList<SpecialtyResponseDto> Specialties,
        IReadOnlyList<ClinicServiceResponseDto> ClinicServices,
        bool IsActive
    );

    public record VeterinarianListItemDto(
        string Id,
        string Name,
        string LicenseNumber,
        bool IsActive
    );

    // EditDto is what the service returns to the GET request to populate the page.
    public record VeterinarianEditDto(
    string Name,
    string? PhoneNumber,
    string LicenseNumber,
    IReadOnlyList<int> SpecialtyIds,
    IReadOnlyList<int> ClinicServiceIds);

    // UpdateDto is what the POST request sends to the service after validation.
    public record UpdateVeterinarianDto(
        string Name,
        string? PhoneNumber,
        string LicenseNumber,
        IReadOnlyList<int> SpecialtyIds,
        IReadOnlyList<int> ClinicServiceIds);
}
