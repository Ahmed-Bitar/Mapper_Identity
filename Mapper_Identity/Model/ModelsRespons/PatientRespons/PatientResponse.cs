namespace Mapper_Identity.Model.ModelsRespons.PatientRespons
{
    public class PatientResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string Gender { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Adres { get; set; } = string.Empty;
        public string DiseaseName { get; set; } = string.Empty;
        public string? HistoryOfIllness { get; set; }
    }
}
