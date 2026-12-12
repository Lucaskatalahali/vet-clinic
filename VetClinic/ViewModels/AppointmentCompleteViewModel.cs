using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using VetClinic.Dtos;

namespace VetClinic.ViewModels
{
    public class AppointmentCompleteViewModel
    {
        // Reload display data from the database on both GET and POST.
        [BindNever]
        [ValidateNever]
        public AppointmentDetailsDto Appointment { get; set; } = null!;

        [StringLength(700, ErrorMessage = "The examination note cannot exceed 700 characters.")]
        [Display(Name = "Examination note (optional)")]
        public string? ExaminationNote { get; set; }

        [Display(Name = "Vaccine administered")]
        public int? VaccineId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Next dose date (optional)")]
        public DateOnly? NextDoseDate { get; set; }

        // The server supplies the options. The form posts the selected VaccineId.
        [BindNever]
        [ValidateNever]
        public List<SelectListItem> VaccineOptions { get; set; } = [];
    }
}