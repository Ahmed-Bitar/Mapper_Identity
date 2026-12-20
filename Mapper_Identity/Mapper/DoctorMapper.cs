using Mapper_Identity.Model.Models;
using Mapper_Identity.Model.ModelsRespons.DoctorRespons;
using Mapster;

namespace Mapper_Identity.Mapper
{
    public class DoctorMapper : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<CreatDoctorRespons, Doctor>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.Patients);

            config.NewConfig<Doctor, DoctorResponse>()
                .Map(dest => dest.Specialty, src => src.Specialty.ToString())
                .Map(dest => dest.PatientsCount, src => src.Patients.Count);
        }
    }
}
