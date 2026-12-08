using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class VeterinarianCreateViewModel
    {
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters.")]
        [Display(Name = "Full Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Invalid phone number.")]
        [Display(Name = "Phone number (optional)")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "License number is required.")]
        [StringLength(50, ErrorMessage = "License number cannot be longer than 50 characters.")]
        [Display(Name = "License Number")]
        public string LicenseNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Initial password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the initial password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm initial password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "Specialties (optional)")]
        public List<int>? SelectedSpecialtyIds { get; set; } = [];

        public List<SelectListItem> SpecialtyOptions { get; set; } = [];

        [Display(Name = "Clinic services")]
        [MinLength(1, ErrorMessage = "Select at least one clinic service.")]
        public List<int> SelectedClinicServiceIds { get; set; } = [];

        public List<SelectListItem> ClinicServiceOptions { get; set; } = [];
    }
}