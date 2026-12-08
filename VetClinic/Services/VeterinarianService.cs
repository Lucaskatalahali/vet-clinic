using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class VeterinarianService
    {
        private readonly AppDbContext _dbContext;
        private readonly UserManager<User> _userManager;

        public VeterinarianService(AppDbContext dbContext, UserManager<User> userManager)
        {
            _dbContext = dbContext;
            _userManager = userManager;
        }

        public async Task<(IdentityResult Result, string? UserId)> CreateAsync(
            CreateVeterinarianDto inputDto)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            // Inactive services can still be assigned to a veterinarian.
            var clinicServices = await _dbContext.ClinicServices
                .Where(s => inputDto.ClinicServiceIds.Contains(s.Id))
                .ToListAsync();

            if (clinicServices.Count == 0)
            {
                var error = new IdentityError
                {
                    Code = "NoClinicServicesFound",
                    Description = "Select at least one existing clinic service."
                };

                return (IdentityResult.Failed(error), null);
            }

            var specialties = await _dbContext.Specialties
                .Where(s => inputDto.SpecialtyIds.Contains(s.Id))
                .ToListAsync();

            var email = inputDto.Email.Trim();

            var user = new User
            {
                Name = inputDto.Name.Trim(),
                Email = email,
                UserName = email,
                PhoneNumber = string.IsNullOrWhiteSpace(inputDto.PhoneNumber)
                    ? null
                    : inputDto.PhoneNumber.Trim(),

                // The clinic admin confirms the address when registering the veterinarian.
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, inputDto.Password);

            if (!createResult.Succeeded)
            {
                return (createResult, null);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Veterinarian");

            if (!roleResult.Succeeded)
            {
                return (roleResult, null);
            }

            var veterinarian = new Veterinarian
            {
                Id = user.Id,
                LicenseNumber = inputDto.LicenseNumber.Trim(),
                Specialties = specialties,
                ClinicServices = clinicServices
            };

            _dbContext.Veterinarians.Add(veterinarian);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                pg.ConstraintName == "IX_Veterinarians_LicenseNumber")
            {
                var error = new IdentityError
                {
                    Code = "DuplicateLicenseNumber",
                    Description = "A veterinarian with this license number already exists."
                };

                return (IdentityResult.Failed(error), null);
            }

            await transaction.CommitAsync();

            return (IdentityResult.Success, user.Id);
        }

        public async Task<List<SpecialtyOptionDto>> ListSpecialtyOptionsAsync()
        {
            return await _dbContext.Specialties
                .OrderBy(s => s.Name)
                .Select(s => new SpecialtyOptionDto(s.Id, s.Name))
                .ToListAsync();
        }

        public async Task<List<ClinicServiceOptionDto>> ListClinicServiceOptionsAsync()
        {
            return await _dbContext.ClinicServices
                .OrderBy(s => s.Name)
                .Select(s => new ClinicServiceOptionDto(s.Id, s.Name, s.IsActive))
                .ToListAsync();
        }
    }
}