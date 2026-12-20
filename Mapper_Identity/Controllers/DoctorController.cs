using Mapper_Identity.DbContext;
using Mapper_Identity.Model.Models;
using Mapper_Identity.Model.ModelsRespons.DoctorRespons;
using Mapper_Identity.Model.ModelsRespons.PatientRespons;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Mapper_Identity.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorController : ControllerBase
    {
        private const string AdminRoles = "Hospital Manager,Admin";
        private const string DoctorRoleName = "Doctor";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly AppDbContext _context;

        public DoctorController(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            AppDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

       

        [HttpPost("register-doctor")]
        [Authorize(Roles = AdminRoles)]
        public async Task<IActionResult> RegisterDoctor(
            [FromBody] CreatDoctorRespons model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existing = await _userManager.FindByEmailAsync(model.Email);

            if (existing != null)
            {
                return Conflict(new
                {
                    Message = "Email is already associated with another account."
                });
            }

            var doctor = model.Adapt<Doctor>();
            doctor.UserType = "Doctor";
            doctor.UserName = model.Email;
            doctor.EmailConfirmed = true;
            doctor.JoindedTime = DateTimeOffset.UtcNow;

            var result = await _userManager.CreateAsync(doctor, model.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            if (!await _roleManager.RoleExistsAsync(DoctorRoleName))
            {
                var createRole = await _roleManager.CreateAsync(
                    new ApplicationRole(DoctorRoleName));

                if (!createRole.Succeeded)
                    return BadRequest(createRole.Errors);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                doctor, DoctorRoleName);

            if (!roleResult.Succeeded)
                return BadRequest(roleResult.Errors);

            return Ok(new
            {
                Message = "Doctor registered successfully",
                DoctorId = doctor.Id,
                Email = doctor.Email
            });
        }

        [HttpGet]
        [Authorize(Roles = AdminRoles)]
        public async Task<IActionResult> GetAll(
            [FromQuery] DoctorSpecialty? specialty)
        {
            var query = _context.Doctors
                .AsNoTracking()
                .Include(d => d.Patients)
                .Where(d => !d.IsDeleted);

            if (specialty.HasValue)
                query = query.Where(d => d.Specialty == specialty.Value);

            var doctors = await query
                .OrderBy(d => d.Name)
                .ToListAsync();

            return Ok(doctors.Adapt<List<DoctorResponse>>());
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = AdminRoles)]
        public async Task<IActionResult> GetById(int id)
        {
            var doctor = await _context.Doctors
                .AsNoTracking()
                .Include(d => d.Patients)
                .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

            if (doctor == null)
                return NotFound(new { Message = "Doctor not found." });

            return Ok(doctor.Adapt<DoctorResponse>());
        }

        [HttpPatch("edit-doctor/{id:int}")]
        [Authorize(Roles = AdminRoles)]
        public async Task<IActionResult> EditDoctor(
            int id, [FromBody] EditDoctorRespons model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user is not Doctor doctor || doctor.IsDeleted)
                return NotFound(new { Message = "Doctor not found." });

            if (model.Name != null)
                doctor.Name = model.Name;

            if (model.PhoneNumber != null)
                doctor.PhoneNumber = model.PhoneNumber;

            if (model.Gender != null)
                doctor.Gender = model.Gender;

            if (model.Specialty.HasValue)
                doctor.Specialty = model.Specialty.Value;

            if (model.Salery.HasValue)
                doctor.Salery = model.Salery.Value;

            if (model.ConditionJoind != null)
                doctor.ConditionJoind = model.ConditionJoind;

            if (model.Email != null && model.Email != doctor.Email)
            {
                var existingEmail = await _userManager.FindByEmailAsync(
                    model.Email);

                if (existingEmail != null && existingEmail.Id != doctor.Id)
                {
                    return Conflict(new
                    {
                        Message = "Email is already associated with another account."
                    });
                }

                var emailResult = await _userManager.SetEmailAsync(
                    doctor, model.Email);

                if (!emailResult.Succeeded)
                    return BadRequest(emailResult.Errors);

                await _userManager.SetUserNameAsync(doctor, model.Email);
            }

            var result = await _userManager.UpdateAsync(doctor);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new
            {
                Message = "Doctor updated successfully.",
                DoctorId = doctor.Id,
                Name = doctor.Name,
                Email = doctor.Email
            });
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = AdminRoles)]
        public async Task<IActionResult> DeleteDoctor(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user is not Doctor doctor || doctor.IsDeleted)
                return NotFound(new { Message = "Doctor not found." });

            doctor.IsDeleted = true;
            doctor.LockoutEnabled = true;
            doctor.LockoutEnd = DateTimeOffset.MaxValue;

            var result = await _userManager.UpdateAsync(doctor);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { Message = "Doctor deleted successfully." });
        }


        [HttpGet("my-patients")]
        [Authorize(Roles = DoctorRoleName)]
        public async Task<IActionResult> GetMyPatients()
        {
            var doctorId = GetCurrentUserId();

            if (doctorId == null)
                return Unauthorized();

            var doctor = await _context.Doctors
                .AsNoTracking()
                .Include(d => d.Patients)
                .FirstOrDefaultAsync(d => d.Id == doctorId && !d.IsDeleted);

            if (doctor == null)
                return NotFound(new { Message = "Doctor not found." });

            var patients = doctor.Patients
                .Where(p => !p.IsDeleted)
                .ToList();

            return Ok(patients.Adapt<List<PatientResponse>>());
        }

        [HttpGet("my-patients/{patientId:int}")]
        [Authorize(Roles = DoctorRoleName)]
        public async Task<IActionResult> GetMyPatient(int patientId)
        {
            var doctorId = GetCurrentUserId();

            if (doctorId == null)
                return Unauthorized();

            var patient = await _context.Patients
                .AsNoTracking()
                .Where(p => p.Id == patientId && !p.IsDeleted)
                .Where(p => p.Doctors.Any(d => d.Id == doctorId))
                .FirstOrDefaultAsync();

            if (patient == null)
                return NotFound(new { Message = "Patient not found." });

            return Ok(patient.Adapt<PatientResponse>());
        }

        [HttpPatch("my-patients/{patientId:int}/history")]
        [Authorize(Roles = DoctorRoleName)]
        public async Task<IActionResult> UpdatePatientHistory(
            int patientId, [FromBody] UpdatePatientHistoryRequest model)
        {
            var doctorId = GetCurrentUserId();

            if (doctorId == null)
                return Unauthorized();

            var patient = await _context.Patients
                .Where(p => p.Id == patientId && !p.IsDeleted)
                .Where(p => p.Doctors.Any(d => d.Id == doctorId))
                .FirstOrDefaultAsync();

            if (patient == null)
                return NotFound(new { Message = "Patient not found." });

            if (model.DiseaseName != null)
                patient.DiseaseName = model.DiseaseName;

            if (model.HistoryOfIllness != null)
                patient.HistoryOfIllness = model.HistoryOfIllness;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Patient record updated successfully.",
                PatientId = patient.Id
            });
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id) ? id : null;
        }
    }

 
}
