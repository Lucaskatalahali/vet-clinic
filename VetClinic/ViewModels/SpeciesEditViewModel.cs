using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetClinic.ViewModels
{
    public class SpeciesEditViewModel
    {
        // Displayed on the edit page and loaded from the database.
        [BindNever]
        public string? Name { get; set; }

        public bool IsActive { get; set; }
    }
}