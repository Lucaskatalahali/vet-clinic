using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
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
    }
}