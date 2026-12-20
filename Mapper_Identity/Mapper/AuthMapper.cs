
using Mapster;
using Mapper_Identity.Model.Models;
using Mapper_Identity.Model.ModelsRespons.LoginRespons;

namespace Mapper_Identity.Mapper
{
    public class AuthMapper : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<ApplicationUser, LoginResponse>()
                .Map(dest => dest.Email, src => src.Email);
        }
        
    }
}
