using System.ComponentModel.DataAnnotations;
using Mapper_Identity.Model.Models;

namespace Mapper_Identity.Model.ModelsRespons.DoctorRespons
{
    public class CreatDoctorRespons
    {
        [Required]
        [Display(Name = "Full Name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public string Gender { get; set; } = string.Empty;

        [Required]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required]
        public DoctorSpecialty Specialty { get; set; }

        [Range(0, int.MaxValue)]
        public int Salery { get; set; }

        public string ConditionJoind { get; set; } = string.Empty;
    }
}
