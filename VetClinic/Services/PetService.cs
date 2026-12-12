using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;
using VetClinic.Models;
using VetClinic.Models.Enums;

namespace VetClinic.Services
{
    public class PetService
    {
        private readonly AppDbContext _dbContext;

        public PetService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<PetListItemDto>> ListForOwnerAsync(string ownerId)
        {
            return await ActivePetsForOwner(ownerId)
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Select(p => new PetListItemDto(
                    p.Id,
                    p.Name,
                    p.Species.Name,
                    p.Breed))
                .ToListAsync();
        }

        public async Task<PetDetailsDto?> GetDetailsAsync(int petId, string ownerId)
        {
            return await ActivePetsForOwner(ownerId)
                .Where(p => p.Id == petId)
                .Select(p => new PetDetailsDto(
                    p.Id,
                    p.Name,
                    p.Species.Name,
                    p.Breed,
                    p.BirthDate,
                    p.WeightKg))
                .SingleOrDefaultAsync();
        }

        public async Task<IReadOnlyList<SpeciesOptionDto>> ListActiveSpeciesAsync()
        {
            return await _dbContext.Species
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SpeciesOptionDto(s.Id, s.Name))
                .ToListAsync();
        }

        // Returns the new pet ID, or null if the selected species is unavailable.
        public async Task<int?> CreateAsync(string ownerId, CreatePetDto inputDto)
        {
            var speciesIsAvailable = await _dbContext.Species
                .AnyAsync(s => s.Id == inputDto.SpeciesId && s.IsActive);

            if(!speciesIsAvailable)
            {
                return null;
            }

            var pet = new Pet
            {
                OwnerId = ownerId,
                Name = inputDto.Name.Trim(),
                SpeciesId = inputDto.SpeciesId,
                Breed = NormalizeBreed(inputDto.Breed),
                BirthDate = inputDto.BirthDate,
                WeightKg = inputDto.WeightKg
            };

            _dbContext.Pets.Add(pet);
            await _dbContext.SaveChangesAsync();

            return pet.Id;
        }

        public async Task<bool> UpdateAsync(int petId, string ownerId, UpdatePetDto inputDto)
        {
            var pet = await ActivePetsForOwner(ownerId)
                .SingleOrDefaultAsync(p => p.Id == petId);

            if(pet is null)
            {
                return false;
            }

            pet.Name = inputDto.Name.Trim();
            pet.Breed = NormalizeBreed(inputDto.Breed);
            pet.BirthDate = inputDto.BirthDate;
            pet.WeightKg = inputDto.WeightKg;

            await _dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> RemoveAsync(int petId, string ownerId)
        {
            var pet = await ActivePetsForOwner(ownerId)
                .SingleOrDefaultAsync(p => p.Id == petId);

            if (pet is null)
            {
                return false;
            }

            var appointments = _dbContext.Appointments.Where(a => a.PetId == petId);

            var hasHistory = await _dbContext.VaccinationRecords
                    .AnyAsync(v => v.Appointment.PetId == petId) 
                    || await appointments
                    .AnyAsync(a => a.Status == AppointmentStatus.Completed);

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            if (hasHistory)
            {
                // Cancel outstanding bookings and preserve the appointment history.
                await appointments
                    .Where(a => a.Status == AppointmentStatus.Pending ||
                                a.Status == AppointmentStatus.Approved)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(a => a.Status, AppointmentStatus.Cancelled));

                pet.Name = $"Archived pet #{pet.Id}";
                pet.OwnerId = null;
                pet.PhotoPath = null;
                pet.ArchivedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                // Remove dependent appointments before deleting the pet.
                await appointments
                    .Where(a => a.Status != AppointmentStatus.Completed)
                    .ExecuteDeleteAsync();

                _dbContext.Pets.Remove(pet);
            }

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        public async Task<PetRemovalPreviewDto?> GetRemovalPreviewAsync(int petId, string ownerId)
        {
            return await ActivePetsForOwner(ownerId)
                .Where(p => p.Id == petId)
                .Select(p => new PetRemovalPreviewDto(
                    p.Id,
                    p.Name,
                    // Use the same archive rule shown to the owner on the confirmation page.
                    _dbContext.VaccinationRecords.Any(v => v.Appointment.PetId == p.Id) ||
                    _dbContext.Appointments.Any(a =>
                        a.PetId == p.Id && a.Status == AppointmentStatus.Completed)))
                .SingleOrDefaultAsync();
        }

        private IQueryable<Pet> ActivePetsForOwner(string ownerId)
        {
            return _dbContext.Pets
                .Where(p => p.OwnerId == ownerId && p.ArchivedAt == null);
        }

        private static string? NormalizeBreed(string? breed)
        {
            return string.IsNullOrWhiteSpace(breed) ? null : breed.Trim();
        }
    }
}
