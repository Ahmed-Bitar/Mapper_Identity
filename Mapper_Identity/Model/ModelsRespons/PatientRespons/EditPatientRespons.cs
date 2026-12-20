using System.ComponentModel.DataAnnotations;

namespace Mapper_Identity.Model.ModelsRespons.PatientRespons
{
    public class EditPatientRespons
    {
        public string? Name { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Gender { get; set; }

        public int? Age { get; set; }

        public string? Adres { get; set; }

        [EmailAddress]
        public string? Email { get; set; }
    }
}
