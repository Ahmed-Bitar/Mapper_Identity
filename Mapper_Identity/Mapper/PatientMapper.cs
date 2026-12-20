using Mapper_Identity.Model.Models;
using Mapper_Identity.Model.ModelsRespons.PatientRespons;
using Mapster;

namespace Mapper_Identity.Mapper
{
    public class PatientMapper : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<Patient, CreatPatientRespons>();
            config.NewConfig<CreatPatientRespons, Patient>();

            config.NewConfig<Patient, EditPatientRespons>();
            config.NewConfig<EditPatientRespons, Patient>();

            config.NewConfig<Patient, PatientResponse>();
        }
    }
}
