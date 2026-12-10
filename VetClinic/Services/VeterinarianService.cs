using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Models.Enums;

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

        public async Task<VeterinarianDetailsDto?> GetDetailsAsync(string id)
        {
            return await _dbContext.Veterinarians
                .AsNoTracking()
                .Where(v => v.Id == id)
                .Select(v => new VeterinarianDetailsDto(
                    v.User.Name,
                    v.User.Email!,
                    v.LicenseNumber,
                    v.User.PhoneNumber,
                    v.Specialties
                        .OrderBy(s => s.Name)
                        .Select(s => new SpecialtyResponseDto(s.Name))
                        .ToList(),
                    v.ClinicServices
                        .OrderBy(c => c.Name)
                        .Select(c => new ClinicServiceResponseDto(c.Name, c.IsActive))
                        .ToList(),
                    v.IsActive
                ))
                .FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<VeterinarianListItemDto>> ListAsync()
        {
            return await _dbContext.Veterinarians
                .OrderBy(v => v.User.Name)
                .ThenBy(v => v.Id)
                .Select(v => new VeterinarianListItemDto(
                    v.Id,
                    v.User.Name,
                    v.LicenseNumber,
                    v.IsActive)
                )
                .ToListAsync();
        }

        public async Task<VeterinarianEditDto?> GetForEditAsync(string id)
        {
            return await _dbContext.Veterinarians
                .Where(v => v.Id == id)
                .Select(v => new VeterinarianEditDto(
                    v.User.Name,
                    v.User.PhoneNumber,
                    v.LicenseNumber,
                    v.Specialties.Select(s => s.Id).ToList(),
                    v.ClinicServices.Select(s => s.Id).ToList()))
                .SingleOrDefaultAsync();
        }

        public async Task<IdentityResult?> UpdateAsync(string id, UpdateVeterinarianDto inputDto)
        {
            var veterinarian = await _dbContext.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Specialties)
                .Include(v => v.ClinicServices)
                .SingleOrDefaultAsync(v => v.Id == id);

            if (veterinarian is null)
            {
                return null;
            }

            // Inactive services can still be assigned to a veterinarian.
            var clinicServices = await _dbContext.ClinicServices
                .Where(s => inputDto.ClinicServiceIds.Contains(s.Id))
                .ToListAsync();

            if (clinicServices.Count == 0)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "NoClinicServicesFound",
                    Description = "Select at least one existing clinic service."
                });
            }

            var specialties = await _dbContext.Specialties
                .Where(s => inputDto.SpecialtyIds.Contains(s.Id))
                .ToListAsync();

            veterinarian.User.Name = inputDto.Name.Trim();
            veterinarian.LicenseNumber = inputDto.LicenseNumber.Trim();

            var phoneNumber = string.IsNullOrWhiteSpace(inputDto.PhoneNumber)
                ? null
                : inputDto.PhoneNumber.Trim();

            if (veterinarian.User.PhoneNumber != phoneNumber)
            {
                veterinarian.User.PhoneNumber = phoneNumber;
                veterinarian.User.PhoneNumberConfirmed = false;
            }

            veterinarian.Specialties = specialties;
            veterinarian.ClinicServices = clinicServices;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException pg &&
                pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                pg.ConstraintName == "IX_Veterinarians_LicenseNumber")
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "DuplicateLicenseNumber",
                    Description = "A veterinarian with this license number already exists."
                });
            }

            return IdentityResult.Success;
        }

        public async Task<IdentityResult?> DeactivateAsync(string id)
        {
            var veterinarian = await _dbContext.Veterinarians.FindAsync(id);

            if (veterinarian is null)
            {
                return null;
            }

            if (!veterinarian.IsActive)
            {
                return IdentityResult.Success;
            }

            var hasOpenAppointments = await _dbContext.Appointments.AnyAsync(a =>
                a.VeterinarianId == id &&
                (a.Status == AppointmentStatus.Pending ||
                 a.Status == AppointmentStatus.Approved));

            if (hasOpenAppointments)
            {
                var error = new IdentityError
                {
                    Code = "VeterinarianHasOpenAppointments",
                    Description = "Reassign or cancel this veterinarian's pending and approved appointments before deactivating the profile."
                };

                return IdentityResult.Failed(error);
            }

            veterinarian.IsActive = false;
            await _dbContext.SaveChangesAsync();

            return IdentityResult.Success;
        }

        public async Task<bool> ReactivateAsync(string id)
        {
            var veterinarian = await _dbContext.Veterinarians.FindAsync(id);

            if (veterinarian is null)
            {
                return false;
            }

            if (!veterinarian.IsActive)
            {
                veterinarian.IsActive = true;
                await _dbContext.SaveChangesAsync();
            }

            return true;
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

        public async Task<IReadOnlyList<VeterinarianAvailabilityDto>?> ListAvailabilityAsync(
            string veterinarianId)
        {
            var veterinarianExists = await _dbContext.Veterinarians
                .AnyAsync(v => v.Id == veterinarianId);

            if (!veterinarianExists)
            {
                return null;
            }

            var intervals = await _dbContext.VeterinarianAvailabilities
                .Where(a => a.VeterinarianId == veterinarianId)
                .Select(a => new VeterinarianAvailabilityDto(
                    a.Id,
                    a.DayOfWeek,
                    a.StartTime,
                    a.EndTime))
                .ToListAsync();

            // DayOfWeek is stored as text. Sort the weekly schedule from Monday to Sunday.
            return intervals
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .ToList();
        }

        public Task<VeterinarianAvailabilityDto?> GetAvailabilityAsync(
            string veterinarianId, int id)
        {
            // Both IDs must match so the URL always refers to this veterinarian's interval.
            return _dbContext.VeterinarianAvailabilities
                .Where(a => a.VeterinarianId == veterinarianId && a.Id == id)
                .Select(a => new VeterinarianAvailabilityDto(
                    a.Id,
                    a.DayOfWeek,
                    a.StartTime,
                    a.EndTime))
                .SingleOrDefaultAsync();
        }

        public Task<(bool Found, string? Error)> AddAvailabilityAsync(
            string veterinarianId, SaveVeterinarianAvailabilityDto input)
        {
            return SaveAvailabilityAsync(veterinarianId, null, input);
        }

        public Task<(bool Found, string? Error)> UpdateAvailabilityAsync(
            string veterinarianId, int id,
            SaveVeterinarianAvailabilityDto input)
        {
            return SaveAvailabilityAsync(veterinarianId, id, input);
        }

        private async Task<(bool Found, string? Error)> SaveAvailabilityAsync(
            string veterinarianId,
            int? intervalId,
            SaveVeterinarianAvailabilityDto input)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            // Serialize schedule changes for this veterinarian. Other vets can be edited independently.
            var veterinarians = await _dbContext.Veterinarians
                .FromSqlInterpolated($"""
            SELECT * FROM "Veterinarians"
            WHERE "Id" = {veterinarianId}
            FOR UPDATE
            """)
                .AsNoTracking()
                .ToListAsync();

            if (veterinarians.Count == 0)
            {
                return (false, null);
            }

            VeterinarianAvailability interval;

            if (intervalId is int id)
            {
                var existing = await _dbContext.VeterinarianAvailabilities
                    .SingleOrDefaultAsync(a => a.VeterinarianId == veterinarianId && a.Id == id);

                if (existing is null)
                {
                    return (false, null);
                }

                interval = existing;
            }
            else
            {
                interval = new VeterinarianAvailability
                {
                    VeterinarianId = veterinarianId
                };
            }

            if (!Enum.IsDefined(input.DayOfWeek) || input.EndTime <= input.StartTime)
            {
                return (true, "Select a valid weekday and an end time later than the start time.");
            }

            // Keep the clinic schedule stable until this availability change is committed.
            await _dbContext.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "ClinicOpeningHours" IN SHARE MODE""");

            var openingHours = await _dbContext.ClinicOpeningHours
                .AsNoTracking()
                .Where(h => h.DayOfWeek == input.DayOfWeek)
                .OrderBy(h => h.StartTime)
                .ToListAsync();

            if (!ClinicScheduleRules.CoversInterval(openingHours, input.StartTime, input.EndTime))
            {
                return (true, "The clinic must be open for the entire availability interval.");
            }

            var sameDayIntervals = _dbContext.VeterinarianAvailabilities
                .Where(a => a.VeterinarianId == veterinarianId &&
                            a.DayOfWeek == input.DayOfWeek);

            if (intervalId is int currentId)
            {
                // An interval must not conflict with itself during an edit.
                sameDayIntervals = sameDayIntervals.Where(a => a.Id != currentId);
            }

            var overlaps = await sameDayIntervals.AnyAsync(a =>
                a.StartTime < input.EndTime && input.StartTime < a.EndTime);

            if (overlaps)
            {
                return (true, "This veterinarian already has an overlapping availability interval.");
            }

            interval.DayOfWeek = input.DayOfWeek;
            interval.StartTime = input.StartTime;
            interval.EndTime = input.EndTime;

            if (intervalId is null)
            {
                _dbContext.VeterinarianAvailabilities.Add(interval);
            }

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, null);
        }

        public async Task<bool> RemoveAvailabilityAsync(string veterinarianId, int id)
        {
            var deletedCount = await _dbContext.VeterinarianAvailabilities
                .Where(a => a.VeterinarianId == veterinarianId && a.Id == id)
                .ExecuteDeleteAsync();

            return deletedCount == 1;
        }
    }
}