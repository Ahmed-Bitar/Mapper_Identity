namespace Mapper_Identity.Model.ModelsRespons.DoctorRespons
{
    public class DoctorResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public int Salery { get; set; }
        public string ConditionJoind { get; set; } = string.Empty;
        public DateTimeOffset JoindedTime { get; set; }
        public int PatientsCount { get; set; }
    }
}
