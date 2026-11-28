namespace VetClinic.Models
{
    public class Pet
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int SpeciesId { get; set; }
        public Species Species { get; set; } = null!;
        public string? Breed { get; set; }  
        public DateOnly BirthDate { get; set; }
        public decimal WeightKg { get; set; }
        public string? PhotoPath { get; set; } 
        public string? OwnerId { get; set; } // Null only in archived records
        public User? Owner { get; set; }
        public DateTimeOffset? ArchivedAt { get; set; } // For archived records, indicates when the record was archived
    }
}
