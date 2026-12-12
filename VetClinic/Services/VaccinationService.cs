using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;

namespace VetClinic.Services
{
    public class VaccinationService
    {
        private readonly AppDbContext _dbContext;

        public VaccinationService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<VaccineOptionDto>> ListVaccineOptionsAsync(int? currentVaccineId = null)
        {
            // Include the original vaccine even if it has been discontinued.
            return await _dbContext.Vaccines
                .Where(v => v.IsActive || v.Id == currentVaccineId)
                .OrderBy(v => v.Name)
                .Select(v => new VaccineOptionDto(v.Id, v.Name))
                .ToListAsync();
        }

        public async Task<VaccinationHistoryDto?> GetHistoryForOwnerAsync(
    int petId,
    string ownerId)
        {
            // Ensure the authenticated owner has access to this active pet.
            var pet = await _dbContext.Pets
                .Where(p => p.Id == petId &&
                            p.OwnerId == ownerId &&
                            p.ArchivedAt == null)
                .Select(p => new
                {
                    p.Id,
                    p.Name
                })
                .SingleOrDefaultAsync();

            if (pet is null)
            {
                return null;
            }

            // Keep historical records even if the vaccine has been discontinued.
            var records = await _dbContext.VaccinationRecords
                .Where(vr => vr.Appointment.PetId == petId)
                .OrderByDescending(vr => vr.AdministeredOn)
                .ThenByDescending(vr => vr.Id)
                .Select(vr => new VaccinationRecordDto(
                    vr.Id,
                    vr.AppointmentId,
                    vr.VaccineId,
                    vr.Vaccine.Name,
                    vr.AdministeredOn,
                    vr.NextDoseDate))
                .ToListAsync();

            return new VaccinationHistoryDto(
                pet.Id,
                pet.Name,
                records);
        }

        public async Task<VaccinationScheduleDto?> GetScheduleForOwnerAsync(
    int petId,
    string ownerId)
        {
            var history = await GetHistoryForOwnerAsync(petId, ownerId);

            if (history is null)
            {
                return null;
            }

            return BuildSchedule(history);
        }

        public static VaccinationScheduleDto BuildSchedule(VaccinationHistoryDto history)
        {
            // Determine today's date using the clinic's local time.
            var clinicTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var clinicNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, clinicTimeZone);
            var today = DateOnly.FromDateTime(clinicNow.DateTime);

            var upcomingDoses = history.Records
                .GroupBy(r => r.VaccineId)
                .Select(group => group
                    .OrderByDescending(r => r.AdministeredOn)
                    .ThenByDescending(r => r.Id)
                    .First())
                // Only the latest dose determines the next expected vaccination.
                .Where(r => r.NextDoseDate.HasValue)
                .OrderBy(r => r.NextDoseDate)
                .Select(r =>
                {
                    var nextDose = r.NextDoseDate!.Value;

                    var status = nextDose < today ? "Overdue"
                        : nextDose == today ? "Due today"
                        : "Upcoming";

                    return new VaccinationScheduleItemDto(
                        r.VaccineId,
                        r.VaccineName,
                        r.AdministeredOn,
                        nextDose,
                        status);
                })
                .ToList();

            return new VaccinationScheduleDto(
                history.PetId,
                history.PetName,
                upcomingDoses);
        }

        public async Task<VaccinationRecordEditDto?> GetForEditAsync(int recordId, string veterinarianId)
        {
            // Only the veterinarian responsible for the appointment can correct the record.
            var record =
                from vaccination in _dbContext.VaccinationRecords
                join pet in _dbContext.Pets
                    on vaccination.Appointment.PetId equals pet.Id
                where vaccination.Id == recordId &&
                      vaccination.Appointment.VeterinarianId == veterinarianId
                select new VaccinationRecordEditDto(
                    vaccination.Id,
                    vaccination.AppointmentId,
                    pet.Name,
                    vaccination.VaccineId,
                    vaccination.Vaccine.Name,
                    vaccination.AdministeredOn,
                    vaccination.NextDoseDate);

            return await record.SingleOrDefaultAsync();
        }

        public async Task<(bool Found, string? Error)> UpdateAsync(
            int recordId,
            string veterinarianId,
            UpdateVaccinationRecordDto input)
        {
            // Verify ownership again because the POST can be submitted independently.
            var record = await _dbContext.VaccinationRecords
                .SingleOrDefaultAsync(vr =>
                    vr.Id == recordId &&
                    vr.Appointment.VeterinarianId == veterinarianId);

            if (record is null)
            {
                return (false, null);
            }

            // Validate against the original administration date stored in the database.
            if (input.NextDoseDate.HasValue &&
                input.NextDoseDate.Value <= record.AdministeredOn)
            {
                return (true,
                    "The next dose date must be later than the administration date.");
            }

            // A discontinued vaccine can remain on its original record.
            // Only newly selected vaccines must be active.
            if (record.VaccineId != input.VaccineId)
            {
                var vaccineIsActive = await _dbContext.Vaccines
                    .AnyAsync(v => v.Id == input.VaccineId && v.IsActive);

                if (!vaccineIsActive)
                {
                    return (true, "The selected vaccine is no longer available.");
                }
            }

            record.VaccineId = input.VaccineId;
            record.NextDoseDate = input.NextDoseDate;

            await _dbContext.SaveChangesAsync();

            return (true, null);
        }

        public async Task<bool> DeleteAsync(int recordId, string veterinarianId)
        {
            // Only the veterinarian responsible for the appointment
            // can delete an incorrectly recorded vaccination.
            var deletedRows = await _dbContext.VaccinationRecords
                .Where(vr => vr.Id == recordId &&
                             vr.Appointment.VeterinarianId == veterinarianId)
                .ExecuteDeleteAsync();

            return deletedRows > 0;
        }
    }
}