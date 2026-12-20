using Mapper_Identity.DbContext;
using Mapper_Identity.Model.Models;
using Mapper_Identity.Model.ModelsRespons.PatientRespons;
using Mapper_Identity.Model.ServisModel;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;

namespace Mapper_Identity.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PatientController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly EmailVerificationService _emailService;
        private readonly ILogger<PatientController> _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly AppDbContext _context;

        private readonly TimeSpan CodeValidityDuration =
            TimeSpan.FromMinutes(1.5);

        public PatientController(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            EmailVerificationService emailService,
            ILogger<PatientController> logger,
            IMemoryCache memoryCache,
            AppDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _emailService = emailService;
            _logger = logger;
            _memoryCache = memoryCache;
            _context = context;
        }

        [AllowAnonymous]
        [HttpPost("send-verification-code")]
        public async Task<IActionResult> SendVerificationCode(
            [FromBody] SendVerificationCodeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                !IsValidEmail(request.Email))
            {
                return BadRequest(new
                {
                    message = "Invalid email address."
                });
            }

            var existingUser = await _userManager.FindByEmailAsync(
                request.Email);

            if (existingUser != null)
            {
                return Conflict(new
                {
                    message = "This email is already associated with an account."
                });
            }

            var verificationCode = GenerateVerificationCode();

            var emailSent = await _emailService.SendVerificationEmail(
                request.Email,
                verificationCode);

            if (!emailSent)
            {
                _logger.LogError(
                    "Failed to send verification code to {Email}.",
                    request.Email);

                return StatusCode(500, new
                {
                    message = "Failed to send verification code."
                });
            }

            var verificationData = new VerificationData
            {
                Code = verificationCode,
                CodeGeneratedTime = DateTime.UtcNow
            };

            _memoryCache.Set(
                request.Email,
                verificationData,
                CodeValidityDuration);

            return Ok(new
            {
                message = "Verification code sent successfully."
            });
        }

        [AllowAnonymous]
        [HttpPost("verify-code")]
        public IActionResult VerifyCode(
            [FromBody] VerifyCodeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Code))
            {
                return BadRequest(new
                {
                    message = "Email and verification code are required."
                });
            }

            if (!_memoryCache.TryGetValue(
                request.Email,
                out VerificationData? savedData))
            {
                return BadRequest(new
                {
                    message = "Verification code has expired or is invalid."
                });
            }

            if (savedData == null ||
                request.Code != savedData.Code)
            {
                return BadRequest(new
                {
                    message = "Invalid verification code."
                });
            }

            var timeElapsed =
                DateTime.UtcNow - savedData.CodeGeneratedTime;

            if (timeElapsed > CodeValidityDuration)
            {
                _memoryCache.Remove(request.Email);

                return BadRequest(new
                {
                    message = "Verification code has expired."
                });
            }

            _memoryCache.Remove(request.Email);

            return Ok(new
            {
                message = "Verification has been completed successfully."
            });
        }

        [AllowAnonymous]
        [HttpPost("register-patient")]
        public async Task<IActionResult> RegisterPatient([FromBody] CreatPatientRespons model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            string roleName = "Patient";

            var user = model.Adapt<Patient>();
            user.UserType = "Patient";
            user.UserName = model.Name.Replace(" ", "");

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            var roleExist = await _roleManager.RoleExistsAsync(roleName);

            if (!roleExist)
            {
                var role = new ApplicationRole(roleName);
                var createRoleResult = await _roleManager.CreateAsync(role);

                if (!createRoleResult.Succeeded)
                    return BadRequest(createRoleResult.Errors);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, roleName);

            if (!roleResult.Succeeded)
                return BadRequest(roleResult.Errors);

            return Ok(new
            {
                Message = "Patient registered successfully",
                UserId = user.Id,
                Email = user.Email
            });
        }





        [Authorize(Roles = "Patient,Hospital Manager,Admin")]
        [HttpPatch("edit-patient/{id}")]
        public async Task<IActionResult> EditPatient(string id, [FromBody] EditPatientRespons model)
        {
            if (User.IsInRole("Patient") &&
                User.FindFirstValue(ClaimTypes.NameIdentifier) != id)
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user is not Patient patient)
            {
                return NotFound(new
                {
                    Message = "Patient not found."
                });
            }

            if (model.Name != null)
                patient.Name = model.Name;

            if (model.PhoneNumber != null)
                patient.PhoneNumber = model.PhoneNumber;

            if (model.Gender != null)
                patient.Gender = model.Gender;

           
            if (model.Adres != null)
                patient.Adres = model.Adres;

            if (model.Email != null)
            {
                if (!IsValidEmail(model.Email))
                {
                    return BadRequest(new
                    {
                        Message = "Invalid email address."
                    });
                }

                var existingEmail = await _userManager.FindByEmailAsync(
                    model.Email);

                if (existingEmail != null && existingEmail.Id != patient.Id)
                {
                    return Conflict(new
                    {
                        Message = "Email is already associated with another account."
                    });
                }

                var emailResult = await _userManager.SetEmailAsync(
                    patient, model.Email);

                if (!emailResult.Succeeded)
                    return BadRequest(emailResult.Errors);
            }

            var result = await _userManager.UpdateAsync(patient);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new
            {
                Message = "Patient updated successfully.",
                PatientId = patient.Id,
                Name = patient.Name,
                Email = patient.Email
            });
        }



        private bool IsValidEmail(string email)
        {
            try
            {
                var address = new System.Net.Mail.MailAddress(email);
                return address.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private string GenerateVerificationCode()
        {
            return Random.Shared.Next(100000, 1000000).ToString();
        }
    }
}
