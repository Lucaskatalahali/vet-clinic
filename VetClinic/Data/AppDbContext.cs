using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models;

namespace VetClinic.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<User>(options)
    {
        public DbSet<Pet> Pets => Set<Pet>();
        public DbSet<Species> Species => Set<Species>();
        public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
        public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
        public DbSet<Specialty> Specialties => Set<Specialty>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<Vaccine> Vaccines => Set<Vaccine>();
        public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
        public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
        public DbSet<ClinicOpeningHours> ClinicOpeningHours => Set<ClinicOpeningHours>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Allows PostgreSQL to compare the weekday and the time range in one constraint.
            builder.HasPostgresExtension("btree_gist");

            // User configurations
            builder.Entity<User>(entity =>
            {
                entity.Property(u => u.Name)
                    .HasMaxLength(100);
            });

            // Veterinarian configurations
            builder.Entity<Veterinarian>(entity =>
            {
                entity.HasOne(v => v.User)
                    .WithOne()
                    .HasForeignKey<Veterinarian>(v => v.Id);

                entity.HasIndex(v => v.LicenseNumber)
                    .IsUnique();

                entity.HasMany(v => v.Specialties)
                    .WithMany();

                entity.HasMany(v => v.ClinicServices)
                    .WithMany();

                entity.Property(v => v.LicenseNumber)
                    .HasMaxLength(50);

                entity.Property(v => v.IsActive)
                    .HasDefaultValue(true);
            });

            // Pet configurations
            builder.Entity<Pet>(entity =>
            {
                entity.HasOne(p => p.Owner)
                    .WithMany()
                    .HasForeignKey(p => p.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Species)
                    .WithMany()
                    .HasForeignKey(p => p.SpeciesId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(p => p.Name)
                    .HasMaxLength(100);

                entity.Property(p => p.Breed)
                    .HasMaxLength(100);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_Pets_WeightKg_Positive",
                        "\"WeightKg\" > 0");

                    table.HasCheckConstraint(
                        "CK_Pets_Owner_ArchivedAt",
                        "(\"ArchivedAt\" IS NULL AND \"OwnerId\" IS NOT NULL) OR " +
                        "(\"ArchivedAt\" IS NOT NULL AND \"OwnerId\" IS NULL)");
                });
            });

            // Species configurations
            builder.Entity<Species>(entity =>
            {
                entity.Property(s => s.Name).HasMaxLength(100);
                entity.HasIndex(s => s.Name).IsUnique();
            });

            // Veterinarian availability configurations
            builder.Entity<VeterinarianAvailability>(entity =>
            {
                entity.HasOne<Veterinarian>()
                    .WithMany()
                    .HasForeignKey(va => va.VeterinarianId);

                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_VeterinarianAvailability_TimeRange",
                    "\"EndTime\" > \"StartTime\""));

                entity.Property(va => va.DayOfWeek)
                    .HasConversion<string>()
                    .HasMaxLength(15);
            });

            // Specialty configurations
            builder.Entity<Specialty>(entity =>
            {
                entity.Property(s => s.Name)
                    .HasMaxLength(100);

                entity.HasIndex(s => s.Name)
                    .IsUnique();
            });

            // Appointment configurations
            builder.Entity<Appointment>(entity =>
            {
                // Preserve appointment history when a related record is deleted.
                entity.HasOne<Pet>()
                    .WithMany()
                    .HasForeignKey(a => a.PetId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Veterinarian>()
                    .WithMany()
                    .HasForeignKey(a => a.VeterinarianId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ClinicService>()
                    .WithMany()
                    .HasForeignKey(a => a.ClinicServiceId)
                    .OnDelete(DeleteBehavior.Restrict);

                // A service can be free, but its duration must be positive.
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_Appointment_PriceAtBooking_NonNegative",
                        "\"PriceAtBooking\" >= 0");

                    table.HasCheckConstraint(
                        "CK_Appointment_DurationMinutes_Positive",
                        "\"DurationMinutes\" > 0");
                });

                entity.Property(a => a.ServiceNameAtBooking)
                    .HasMaxLength(100);

                entity.Property(a => a.PriceAtBooking)
                    .HasPrecision(10, 2);

                entity.Property(a => a.OwnerNote)
                    .HasMaxLength(700);

                entity.Property(a => a.ExaminationNote)
                    .HasMaxLength(700);

                entity.Property(a => a.Status)
                    .HasConversion<string>()
                    .HasMaxLength(30);
            });

            // Vaccine configurations
            builder.Entity<Vaccine>(entity =>
            {
                entity.Property(v => v.Name)
                    .HasMaxLength(100);

                entity.HasIndex(v => v.Name)
                    .IsUnique();
            });

            // Vaccination record configurations
            builder.Entity<VaccinationRecord>(entity =>
            {
                // The appointment identifies both the pet and the veterinarian.
                entity.HasOne(vr => vr.Appointment)
                    .WithMany()
                    .HasForeignKey(vr => vr.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Keep the vaccine catalog entry while an administered dose references it.
                entity.HasOne(vr => vr.Vaccine)
                    .WithMany()
                    .HasForeignKey(vr => vr.VaccineId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_VaccinationRecord_NextDoseDate",
                    "\"NextDoseDate\" IS NULL OR \"NextDoseDate\" > \"AdministeredOn\""));
            });

            // Clinic service configurations
            builder.Entity<ClinicService>(entity =>
            {
                entity.Property(cs => cs.Name)
                    .HasMaxLength(100);

                entity.Property(cs => cs.Price)
                    .HasPrecision(10, 2);

                entity.HasIndex(cs => cs.Name)
                    .IsUnique();

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_ClinicService_Price_NonNegative",
                        "\"Price\" >= 0");

                    table.HasCheckConstraint(
                        "CK_ClinicService_DurationMinutes_Range",
                        "\"DurationMinutes\" BETWEEN 1 AND 1440");
                });
            });

            // Clinic opening hours configurations
            builder.Entity<ClinicOpeningHours>(entity =>
            {
                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_ClinicOpeningHours_TimeRange",
                    "\"EndTime\" > \"StartTime\""));

                entity.Property(coh => coh.DayOfWeek)
                    .HasConversion<string>()
                    .HasMaxLength(15);
            });
        }
    }
}
