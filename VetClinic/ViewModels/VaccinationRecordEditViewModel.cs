using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class VaccinationRecordEditViewModel
    {
        // Used to navigate back to the original appointment.
        [BindNever]
        public int AppointmentId { get; set; }

        [BindNever]
        [ValidateNever]
        public string PetName { get; set; } = string.Empty;

        [BindNever]
        [Display(Name = "Administered on")]
        public DateOnly AdministeredOn { get; set; }

        [Required(ErrorMessage = "Select a vaccine.")]
        [Display(Name = "Vaccine administered")]
        public int? VaccineId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Next dose date (optional)")]
        public DateOnly? NextDoseDate { get; set; }

        // Populated by the server when rendering the form.
        [BindNever]
        [ValidateNever]
        public List<SelectListItem> VaccineOptions { get; set; } = [];
    }
}