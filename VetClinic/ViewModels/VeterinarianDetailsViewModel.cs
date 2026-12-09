using VetClinic.Dtos;

namespace VetClinic.ViewModels
{
    public class VeterinarianDetailsViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string LicenseNumber { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public IReadOnlyList<SpecialtyResponseDto> Specialties { get; set; } = [];
        public IReadOnlyList<ClinicServiceResponseDto> ClinicServices { get; set; } = [];
        public bool IsActive { get; set; }
    }
}
