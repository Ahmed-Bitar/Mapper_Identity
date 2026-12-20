namespace Mapper_Identity.Model.Models
{


    public class Patient : ApplicationUser
    {
        public string? HistoryOfIllness { get; set; }

        public int Age { get; set; }

        public string Adres { get; set; } = string.Empty;

        public string DiseaseName { get; set; } = string.Empty;

        public List<Doctor> Doctors { get; set; } = new();
    }
}
