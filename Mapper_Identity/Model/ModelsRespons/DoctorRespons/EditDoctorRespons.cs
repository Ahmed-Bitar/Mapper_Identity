using System.ComponentModel.DataAnnotations;
using Mapper_Identity.Model.Models;

namespace Mapper_Identity.Model.ModelsRespons.DoctorRespons
{
    public class EditDoctorRespons
    {
        public string? Name { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Gender { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        public DoctorSpecialty? Specialty { get; set; }

        [Range(0, int.MaxValue)]
        public int? Salery { get; set; }

        public string? ConditionJoind { get; set; }
    }
}
