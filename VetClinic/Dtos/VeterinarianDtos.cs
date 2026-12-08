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
}
