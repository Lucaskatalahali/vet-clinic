using VetClinic.Dtos;

namespace VetClinic.ViewModels
{
    public class VaccinationRecordsViewModel
    {
        public VaccinationHistoryDto History { get; set; } = null!;

        public VaccinationScheduleDto Schedule { get; set; } = null!;
    }
}