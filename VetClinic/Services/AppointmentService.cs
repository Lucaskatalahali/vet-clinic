using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Dtos;
using System.Data;
using Npgsql;
using VetClinic.Models;
using VetClinic.Models.Enums;

namespace VetClinic.Services
{
    public class AppointmentService
    {
        private readonly AppDbContext _dbContext;
        internal static readonly TimeZoneInfo ClinicTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        public AppointmentService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(int? AppointmentId, string? Error)> CreateAsync(string ownerId, CreateAppointmentDto input)
        {
            var startsAtUtc = input.ScheduledFor.ToUniversalTime();

            if (startsAtUtc <= DateTimeOffset.UtcNow)
            {
                return (null, "Select a future appointment date and time.");
            }

            var ownerNote = input.OwnerNote?.Trim();

            if (ownerNote is { Length: > 700 })
            {
                return (null, "Your note cannot be longer than 700 characters.");
            }

            // Concurrent booking requests must not both reserve the same pet or veterinarian.
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

            try
            {
                var ownsPet = await _dbContext.Pets.AnyAsync(p =>
                    p.Id == input.PetId &&
                    p.OwnerId == ownerId &&
                    p.ArchivedAt == null);

                if (!ownsPet)
                {
                    return (null, "The selected pet is unavailable.");
                }

                var clinicService = await _dbContext.ClinicServices
                    .Where(s => s.Id == input.ClinicServiceId && s.IsActive)
                    .Select(s => new { s.Name, s.Price, s.DurationMinutes })
                    .SingleOrDefaultAsync();

                if (clinicService is null)
                {
                    return (null, "The selected clinic service is no longer available.");
                }

                var veterinarianOffersService = await _dbContext.Veterinarians.AnyAsync(v =>
                    v.Id == input.VeterinarianId &&
                    v.IsActive &&
                    v.ClinicServices.Any(s => s.Id == input.ClinicServiceId));

                if (!veterinarianOffersService)
                {
                    return (null, "The selected veterinarian is unavailable for this service.");
                }

                var endsAtUtc = startsAtUtc.AddMinutes(clinicService.DurationMinutes);
                var localStart = TimeZoneInfo.ConvertTime(startsAtUtc, ClinicTimeZone);
                var localEnd = TimeZoneInfo.ConvertTime(endsAtUtc, ClinicTimeZone);

                // Weekly opening hours and availability intervals belong to a single local day.
                if (localStart.Date != localEnd.Date)
                {
                    return (null, "The appointment must start and finish on the same clinic day.");
                }

                var day = localStart.DayOfWeek;
                var startTime = TimeOnly.FromDateTime(localStart.DateTime);
                var endTime = TimeOnly.FromDateTime(localEnd.DateTime);

                var openingHours = await _dbContext.ClinicOpeningHours
                    .AsNoTracking()
                    .Where(h => h.DayOfWeek == day)
                    .OrderBy(h => h.StartTime)
                    .ToListAsync();

                if (!ClinicScheduleRules.CoversInterval(openingHours, startTime, endTime))
                {
                    return (null, "The clinic must be open for the entire appointment.");
                }

                var availability = await _dbContext.VeterinarianAvailabilities
                    .AsNoTracking()
                    .Where(a => a.VeterinarianId == input.VeterinarianId &&
                                a.DayOfWeek == day)
                    .OrderBy(a => a.StartTime)
                    .ToListAsync();

                if (!CoversVeterinarianAvailability(
                        availability, startTime, endTime))
                {
                    return (null,
                        "The veterinarian is unavailable for part of this appointment.");
                }

                // Recheck conflicts when booking, since availability may have changed.
                var hasConflict = await BlockingAppointments()
                    .AnyAsync(a =>
                        (a.PetId == input.PetId ||
                         a.VeterinarianId == input.VeterinarianId) &&
                        a.ScheduledFor < endsAtUtc &&
                        startsAtUtc < a.ScheduledFor.AddMinutes(a.DurationMinutes));

                if (hasConflict)
                {
                    return (null,
                        "The pet or veterinarian already has an appointment at this time.");
                }

                var appointment = new Appointment
                {
                    PetId = input.PetId,
                    VeterinarianId = input.VeterinarianId,
                    ClinicServiceId = input.ClinicServiceId,
                    CreatedAt = DateTimeOffset.UtcNow,
                    ScheduledFor = startsAtUtc,

                    // Preserve the catalog values agreed at the time of booking.
                    ServiceNameAtBooking = clinicService.Name,
                    PriceAtBooking = clinicService.Price,
                    DurationMinutes = clinicService.DurationMinutes,

                    OwnerNote = string.IsNullOrWhiteSpace(ownerNote) ? null : ownerNote,
                    Status = AppointmentStatus.Pending
                };

                _dbContext.Appointments.Add(appointment);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return (appointment.Id, null);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.SerializationFailure
                })
            {
                return (null, "The schedule changed while you were booking. Please try again.");
            }
            catch (PostgresException ex) when (
                ex.SqlState == PostgresErrorCodes.SerializationFailure)
            {
                // PostgreSQL can also detect a concurrent change when committing.
                return (null, "The schedule changed while you were booking. Please try again.");
            }
        }

        public async Task<IReadOnlyList<AppointmentListItemDto>> ListForOwnerAsync(string ownerId)
        {
            // An appointment belongs to the owner through its pet.
            var appointments =
                from appointment in _dbContext.Appointments
                join pet in _dbContext.Pets
                    on appointment.PetId equals pet.Id
                join veterinarian in _dbContext.Veterinarians
                    on appointment.VeterinarianId equals veterinarian.Id
                where pet.OwnerId == ownerId
                orderby appointment.ScheduledFor descending, appointment.Id descending
                select new AppointmentListItemDto(
                    appointment.Id,
                    pet.Name,
                    veterinarian.User.Name,
                    appointment.ServiceNameAtBooking,
                    appointment.ScheduledFor,
                    appointment.Status);

            return await appointments.ToListAsync();
        }

        public async Task<IReadOnlyList<AppointmentPetOptionDto>> ListPetOptionsAsync(
            string ownerId)
        {
            // Only active pets belonging to the authenticated owner can be booked.
            return await _dbContext.Pets
                .Where(p => p.OwnerId == ownerId && p.ArchivedAt == null)
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Select(p => new AppointmentPetOptionDto(p.Id, p.Name))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ClinicServiceOptionDto>> ListClinicServiceOptionsAsync()
        {
            // A deactivated service remains in booking history but cannot be booked again.
            return await _dbContext.ClinicServices
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new ClinicServiceOptionDto(s.Id, s.Name, s.IsActive))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<AppointmentVeterinarianOptionDto>>
            ListVeterinarianOptionsAsync(int clinicServiceId)
        {
            // A veterinarian can remain assigned to a service after it is deactivated.
            return await _dbContext.Veterinarians
                .Where(v => v.IsActive &&
                            v.ClinicServices.Any(s => s.Id == clinicServiceId && s.IsActive))
                .OrderBy(v => v.User.Name)
                .ThenBy(v => v.Id)
                .Select(v => new AppointmentVeterinarianOptionDto(v.Id, v.User.Name))
                .ToListAsync();
        }

        public async Task<(bool Found, bool Cancelled)> CancelForOwnerAsync(int appointmentId, string ownerId)
        {
            var ownedAppointment = _dbContext.Appointments
                .Where(a => a.Id == appointmentId &&
                            _dbContext.Pets.Any(p => p.Id == a.PetId && p.OwnerId == ownerId));

            var now = DateTimeOffset.UtcNow;

            // Update only if the owner still has access and the appointment is still cancellable.
            var updatedCount = await ownedAppointment
                .Where(a => a.ScheduledFor > now &&
                            (a.Status == AppointmentStatus.Pending ||
                             a.Status == AppointmentStatus.Approved))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(a => a.Status, AppointmentStatus.Cancelled));

            if (updatedCount == 1)
            {
                return (true, true);
            }

            // Scope this check to the owner as well, so another owner's booking stays private.
            var found = await ownedAppointment.AnyAsync();

            return (found, false);
        }

        public async Task<IReadOnlyList<AppointmentListItemDto>> ListForStaffAsync(
            string currentUserId,
            bool isAdmin,
            AppointmentStatus? status = null)
        {
            var query = _dbContext.Appointments.AsQueryable();

            // Administrators can access all appointments.
            // Veterinarians can only access their assigned appointments.
            if (!isAdmin)
            {
                query = query.Where(a => a.VeterinarianId == currentUserId);
            }

            // A null status returns appointments regardless of their current state.
            if (status.HasValue)
            {
                query = query.Where(a => a.Status == status.Value);
            }

            var appointments =
                from appointment in query
                join pet in _dbContext.Pets
                    on appointment.PetId equals pet.Id
                join veterinarian in _dbContext.Veterinarians
                    on appointment.VeterinarianId equals veterinarian.Id
                orderby appointment.ScheduledFor, appointment.Id
                select new AppointmentListItemDto(
                    appointment.Id,
                    pet.Name,
                    veterinarian.User.Name,
                    appointment.ServiceNameAtBooking,
                    appointment.ScheduledFor,
                    appointment.Status);

            return await appointments.ToListAsync();
        }

        public async Task<(bool Found, bool Updated)> ReviewPendingAsync(
            int appointmentId, string currentUserId, bool isAdmin, AppointmentStatus decision)
        {
            if (decision != AppointmentStatus.Approved &&
                decision != AppointmentStatus.Rejected)
            {
                throw new ArgumentOutOfRangeException(nameof(decision));
            }

            var accessibleAppointment = _dbContext.Appointments
                .Where(a => a.Id == appointmentId);

            if (!isAdmin)
            {
                accessibleAppointment = accessibleAppointment
                    .Where(a => a.VeterinarianId == currentUserId);
            }

            // Only the first decision on a pending request can succeed.
            var updatedCount = await accessibleAppointment
                .Where(a => a.Status == AppointmentStatus.Pending)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(a => a.Status, decision));

            if (updatedCount == 1)
            {
                return (true, true);
            }

            // Distinguish a stale page from an appointment the reviewer cannot access.
            var found = await accessibleAppointment.AnyAsync();
            return (found, false);
        }

        public async Task<(bool Found, string? Error)> CompleteAsync(
            int appointmentId,
            string veterinarianId,
            CompleteAppointmentDto input)
        {
            var assignedAppointment = _dbContext.Appointments
                .Where(a => a.Id == appointmentId &&
                            a.VeterinarianId == veterinarianId);

            var appointment = await (
                from a in assignedAppointment
                join service in _dbContext.ClinicServices
                    on a.ClinicServiceId equals service.Id
                select new
                {
                    a.Status,
                    a.ScheduledFor,
                    service.RequiresVaccinationRecord
                })
                .SingleOrDefaultAsync();

            if (appointment is null)
            {
                return (false, null);
            }

            var now = DateTimeOffset.UtcNow;

            if (appointment.Status != AppointmentStatus.Approved ||
                appointment.ScheduledFor > now)
            {
                return (true, "Only an approved appointment whose start time has been reached can be completed.");
            }

            var note = string.IsNullOrWhiteSpace(input.ExaminationNote)
                ? null
                : input.ExaminationNote.Trim();

            if (note is { Length: > 700 })
            {
                return (true, "The examination note cannot exceed 700 characters.");
            }

            VaccinationRecord? vaccinationRecord = null;

            if (appointment.RequiresVaccinationRecord)
            {
                if (input.VaccineId is not int vaccineId)
                {
                    return (true, "Select the vaccine administered.");
                }

                var vaccineIsActive = await _dbContext.Vaccines
                    .AnyAsync(v => v.Id == vaccineId && v.IsActive);

                if (!vaccineIsActive)
                {
                    return (true, "The selected vaccine is no longer available.");
                }

                // Use the clinic's local date, including for appointments completed after midnight UTC.
                var clinicTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
                var clinicNow = TimeZoneInfo.ConvertTime(now, clinicTimeZone);
                var administeredOn = DateOnly.FromDateTime(clinicNow.DateTime);

                if (input.NextDoseDate is DateOnly nextDose && nextDose <= administeredOn)
                {
                    return (true, "The next dose date must be later than the administration date.");
                }

                vaccinationRecord = new VaccinationRecord
                {
                    AppointmentId = appointmentId,
                    VaccineId = vaccineId,
                    AdministeredOn = administeredOn,
                    NextDoseDate = input.NextDoseDate
                };
            }
            else if (input.VaccineId.HasValue || input.NextDoseDate.HasValue)
            {
                return (true, "Vaccination details cannot be submitted for this service.");
            }

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            // Only one submission can move this appointment from Approved to Completed.
            var updatedRows = await assignedAppointment
                .Where(a => a.Status == AppointmentStatus.Approved &&
                            a.ScheduledFor <= now)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(a => a.Status, AppointmentStatus.Completed)
                    .SetProperty(a => a.ExaminationNote, note));

            if (updatedRows == 0)
            {
                return (true, "The appointment changed before it could be completed. Open its details again.");
            }

            if (vaccinationRecord is not null)
            {
                _dbContext.VaccinationRecords.Add(vaccinationRecord);
                await _dbContext.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return (true, null);
        }

        public async Task<AppointmentDetailsDto?> GetDetailsAsync(
            int appointmentId,
            string currentUserId,
            bool isAdmin,
            bool isVeterinarian,
            bool isOwner)
        {
            var appointmentDetails =
                from appointment in _dbContext.Appointments
                join pet in _dbContext.Pets
                    on appointment.PetId equals pet.Id
                join veterinarian in _dbContext.Veterinarians
                    on appointment.VeterinarianId equals veterinarian.Id
                join clinicService in _dbContext.ClinicServices
                    on appointment.ClinicServiceId equals clinicService.Id
                where appointment.Id == appointmentId &&
                      (isAdmin ||
                       (isVeterinarian && appointment.VeterinarianId == currentUserId) ||
                       (isOwner && pet.OwnerId == currentUserId))
                select new AppointmentDetailsDto(
                    appointment.Id,
                    pet.Name,
                    appointment.VeterinarianId,
                    veterinarian.User.Name,
                    appointment.ServiceNameAtBooking,
                    appointment.ScheduledFor,
                    appointment.DurationMinutes,
                    appointment.PriceAtBooking,
                    appointment.Status,
                    appointment.OwnerNote,
                    appointment.ExaminationNote,
                    clinicService.RequiresVaccinationRecord,

                    // Include all vaccine doses administered during this appointment.
                    _dbContext.VaccinationRecords
                        .Where(vr => vr.AppointmentId == appointment.Id)
                        .OrderBy(vr => vr.Id)
                        .Select(vr => new VaccinationRecordDto(
                            vr.Id,
                            vr.AppointmentId,
                            vr.VaccineId,
                            vr.Vaccine.Name,
                            vr.AdministeredOn,
                            vr.NextDoseDate))
                        .ToList());

            // An inaccessible appointment produces the same result as a missing one.
            return await appointmentDetails.SingleOrDefaultAsync();
        }

        public async Task<AvailableSlotsDto?> ListAvailableSlotsAsync(
            string ownerId,
            int petId,
            int clinicServiceId,
            DateOnly date,
            string? veterinarianId = null)
        {
            // Only active pets belonging to the authenticated owner can be selected.
            var pet = await _dbContext.Pets
                .Where(p => p.Id == petId &&
                            p.OwnerId == ownerId &&
                            p.ArchivedAt == null)
                .Select(p => new { p.Id, p.Name })
                .SingleOrDefaultAsync();

            if (pet is null)
            {
                return null;
            }

            var service = await _dbContext.ClinicServices
                .Where(s => s.Id == clinicServiceId && s.IsActive)
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.DurationMinutes,
                    s.Price
                })
                .SingleOrDefaultAsync();

            if (service is null)
            {
                return null;
            }

            var availableVeterinarians =
                new List<VeterinarianAvailableSlotsDto>();

            var result = new AvailableSlotsDto(
                pet.Id,
                pet.Name,
                service.Id,
                service.Name,
                service.DurationMinutes,
                service.Price,
                date,
                availableVeterinarians);

            var now = DateTimeOffset.UtcNow;
            var clinicNow = TimeZoneInfo.ConvertTime(now, ClinicTimeZone);
            var today = DateOnly.FromDateTime(clinicNow.DateTime);

            if (date < today || date == DateOnly.MaxValue)
            {
                return result;
            }

            var day = date.DayOfWeek;

            var openingHours = await _dbContext.ClinicOpeningHours
                .AsNoTracking()
                .Where(h => h.DayOfWeek == day)
                .OrderBy(h => h.StartTime)
                .ToListAsync();

            // An empty opening schedule means the clinic is closed.
            if (openingHours.Count == 0)
            {
                return result;
            }

            var veterinariansQuery = _dbContext.Veterinarians
                .Where(v => v.IsActive &&
                            v.ClinicServices.Any(s => s.Id == clinicServiceId));

            // Consider all eligible veterinarians unless one was requested.
            if (!string.IsNullOrWhiteSpace(veterinarianId))
            {
                veterinariansQuery = veterinariansQuery
                    .Where(v => v.Id == veterinarianId);
            }

            var veterinarians = await veterinariansQuery
                .OrderBy(v => v.User.Name)
                .ThenBy(v => v.Id)
                .Select(v => new
                {
                    v.Id,
                    v.User.Name
                })
                .ToListAsync();

            if (veterinarians.Count == 0)
            {
                return result;
            }

            var veterinarianIds = veterinarians
                .Select(v => v.Id)
                .ToArray();

            // Retrieve availability intervals for all eligible veterinarians.
            var availabilities = await _dbContext.VeterinarianAvailabilities
                .AsNoTracking()
                .Where(a => veterinarianIds.Contains(a.VeterinarianId) &&
                            a.DayOfWeek == day)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            var availabilityByVeterinarian = availabilities
                .ToLookup(a => a.VeterinarianId);

            // Convert the requested clinic day into UTC boundaries.
            var localDayStart = date.ToDateTime(TimeOnly.MinValue);
            var localDayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var dayStartUtc = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(localDayStart, ClinicTimeZone));

            var dayEndUtc = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(localDayEnd, ClinicTimeZone));

            // Load existing bookings once to avoid database queries inside the loops.
            var bookings = await BlockingAppointments()
                .Where(a => (a.PetId == petId ||
                             veterinarianIds.Contains(a.VeterinarianId)) &&
                            a.ScheduledFor < dayEndUtc &&
                            a.ScheduledFor.AddMinutes(a.DurationMinutes) > dayStartUtc)
                .Select(a => new
                {
                    a.PetId,
                    a.VeterinarianId,
                    a.ScheduledFor,
                    a.DurationMinutes
                })
                .ToListAsync();

            // Suggested appointment start times are spaced five minutes apart.
            const int slotIntervalMinutes = 5;

            var firstOpening = openingHours.First().StartTime;
            var lastClosing = openingHours.Max(h => h.EndTime);

            var firstStart = date.ToDateTime(firstOpening);
            var closingTime = date.ToDateTime(lastClosing);

            foreach (var veterinarian in veterinarians)
            {
                var availability =
                    availabilityByVeterinarian[veterinarian.Id];

                if (!availability.Any())
                {
                    continue;
                }

                var availableTimes = new List<string>();

                for (var start = firstStart;
                     start.AddMinutes(service.DurationMinutes) <= closingTime;
                     start = start.AddMinutes(slotIntervalMinutes))
                {
                    var end = start.AddMinutes(service.DurationMinutes);

                    var startTime = TimeOnly.FromDateTime(start);
                    var endTime = TimeOnly.FromDateTime(end);

                    // The clinic must remain open throughout the appointment.
                    if (!ClinicScheduleRules.CoversInterval(
                            openingHours, startTime, endTime))
                    {
                        continue;
                    }

                    // The veterinarian must be available for the entire service.
                    if (!CoversVeterinarianAvailability(
                            availability, startTime, endTime))
                    {
                        continue;
                    }

                    var startsAtUtc = new DateTimeOffset(
                        TimeZoneInfo.ConvertTimeToUtc(start, ClinicTimeZone));

                    if (startsAtUtc <= now)
                    {
                        continue;
                    }

                    var endsAtUtc = startsAtUtc.AddMinutes(
                        service.DurationMinutes);

                    // Both the pet and the veterinarian must be free.
                    var hasConflict = bookings.Any(a =>
                        (a.PetId == petId ||
                         a.VeterinarianId == veterinarian.Id) &&
                        a.ScheduledFor < endsAtUtc &&
                        startsAtUtc < a.ScheduledFor.AddMinutes(a.DurationMinutes));

                    if (hasConflict)
                    {
                        continue;
                    }

                    // Return only the local start time to keep the MCP response compact.
                    availableTimes.Add(start.ToString(
                        "HH:mm", System.Globalization.CultureInfo.InvariantCulture));
                }

                // Exclude veterinarians who have no available appointments.
                if (availableTimes.Count > 0)
                {
                    availableVeterinarians.Add(
                        new VeterinarianAvailableSlotsDto(
                            veterinarian.Id,
                            veterinarian.Name,
                            availableTimes));
                }
            }

            return result;
        }

        private IQueryable<Appointment> BlockingAppointments()
        {
            // Only pending and approved appointments reserve time.
            return _dbContext.Appointments
                .Where(a => a.Status == AppointmentStatus.Pending ||
                            a.Status == AppointmentStatus.Approved);
        }

        private static bool CoversVeterinarianAvailability(
            IEnumerable<VeterinarianAvailability> availability,
            TimeOnly startTime,
            TimeOnly endTime)
        {
            var coveredUntil = startTime;

            // Intervals must be ordered by start time.
            // Adjacent intervals provide continuous coverage.
            foreach (var interval in availability)
            {
                if (interval.StartTime > coveredUntil ||
                    coveredUntil >= endTime)
                {
                    break;
                }

                if (interval.EndTime > coveredUntil)
                {
                    coveredUntil = interval.EndTime;
                }
            }

            return coveredUntil >= endTime;
        }
    }
}