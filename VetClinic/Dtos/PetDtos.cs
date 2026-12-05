namespace VetClinic.Dtos
{
    public record PetListItemDto(
        int Id,
        string Name,
        string SpeciesName,
        string? Breed
    );

    public record PetDetailsDto(
        int Id,
        string Name,
        string SpeciesName,
        string? Breed,
        DateOnly BirthDate,
        decimal WeightKg
    );

    public record SpeciesOptionDto(int Id, string Name);

    public record CreatePetDto(
    string Name,
    int SpeciesId,
    string? Breed,
    DateOnly BirthDate,
    decimal WeightKg);

    public record UpdatePetDto(
    string Name,
    string? Breed,
    DateOnly BirthDate,
    decimal WeightKg);

    public record PetRemovalPreviewDto(int Id, string Name, bool HasHistory);
}
