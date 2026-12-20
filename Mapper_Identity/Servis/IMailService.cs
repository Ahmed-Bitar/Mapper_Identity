using Microsoft.AspNetCore.Mvc;

namespace Mapper_Identity.Servis
{
    public interface IMailService
    {
        Task<IActionResult> SendingTask(int id);
    }
}