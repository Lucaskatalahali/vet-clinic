using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Select a pet.")]
        [Display(Name = "Pet")]
        public int? PetId { get; set; }

        [Required(ErrorMessage = "Select a clinic service.")]
        [Display(Name = "Clinic service")]
        public int? ClinicServiceId { get; set; }

        [Required(ErrorMessage = "Select a veterinarian.")]
        [Display(Name = "Veterinarian")]
        public string? VeterinarianId { get; set; }

        // The form submits the clinic's local date and time without a UTC offset.
        [Required(ErrorMessage = "Select an appointment date and time.")]
        [Display(Name = "Appointment date and time")]
        public DateTime? ScheduledFor { get; set; }

        [StringLength(700, ErrorMessage = "Your note cannot be longer than 700 characters.")]
        [Display(Name = "Note (optional)")]
        public string? OwnerNote { get; set; }

        // Reload these options whenever the controller displays the form after a validation error.
        public List<SelectListItem> PetOptions { get; set; } = [];
        public List<SelectListItem> ClinicServiceOptions { get; set; } = [];
        public List<SelectListItem> VeterinarianOptions { get; set; } = [];
    }
}