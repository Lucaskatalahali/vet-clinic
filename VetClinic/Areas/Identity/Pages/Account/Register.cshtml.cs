using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<User> _userManager;
        private readonly AppDbContext _dbContext;

        public RegisterModel(UserManager<User> userManager, AppDbContext db)
        {
            _userManager = userManager;
            _dbContext = db;
        }
        public class InputModel
        {
            [Required(ErrorMessage = "Name is required")]
            [StringLength(100, ErrorMessage = "Name cannot be longer than 100 characters")]
            [Display(Name = "Full Name")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Email is required")]
            [EmailAddress(ErrorMessage = "Invalid email address")]
            public string Email { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Invalid phone number")]
            public string? PhoneNumber { get; set; }

            [Required(ErrorMessage = "Password is required")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirm the password")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare(nameof(Password), ErrorMessage = "Password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }


        [BindProperty]
        public InputModel Input { get; set; } = new();
        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var email = Input.Email.Trim();
            var user = new User
            {
                Name = Input.Name.Trim(),
                Email = email,
                UserName = email,
                PhoneNumber = Input.PhoneNumber?.Trim()
            };

            // A public registration is complete only when the account has the Owner role.

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            var createResult = await _userManager.CreateAsync(user, Input.Password);

            if (!createResult.Succeeded)
            {
                foreach(var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return Page();
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Owner");

            if (!roleResult.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty, 
                    "We couldn't complete your registration. Please try again.");

                return Page();
            }

            await transaction.CommitAsync();

            return RedirectToPage("./RegisterConfirmation", new { email });
        }
    }
}
