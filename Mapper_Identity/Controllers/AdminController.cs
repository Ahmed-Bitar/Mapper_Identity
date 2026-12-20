using Mapper_Identity.DbContext;
using Mapper_Identity.Model.Models;
using Mapper_Identity.Model.ModelsRespons.DoctorRespons;
using Mapper_Identity.Model.ModelsRespons.PatientRespons;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mapper_Identity.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Hospital Manager,Admin")]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            AppDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var doctors = await _context.Doctors
                .CountAsync(d => !d.IsDeleted);

            var patients = await _context.Patients
                .CountAsync(p => !p.IsDeleted);

            var patientsWithoutDoctor = await _context.Patients
                .CountAsync(p => !p.IsDeleted && !p.Doctors.Any());

            var doctorsBySpecialty = await _context.Doctors
                .Where(d => !d.IsDeleted)
                .GroupBy(d => d.Specialty)
                .Select(g => new { Specialty = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();

            return Ok(new
            {
                TotalDoctors = doctors,
                TotalPatients = patients,
                PatientsWithoutDoctor = patientsWithoutDoctor,
                DoctorsBySpecialty = doctorsBySpecialty
            });
        }

        [HttpGet("patients")]
        public async Task<IActionResult> GetPatients(
            [FromQuery] string? search)
        {
            var query = _context.Patients
                .AsNoTracking()
                .Where(p => !p.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search) ||
                    (p.Email != null && p.Email.Contains(search)));
            }

            var patients = await query
                .OrderBy(p => p.Name)
                .ToListAsync();

            return Ok(patients.Adapt<List<PatientResponse>>());
        }

        [HttpGet("patients/{id:int}")]
        public async Task<IActionResult> GetPatient(int id)
        {
            var patient = await _context.Patients
                .AsNoTracking()
                .Include(p => p.Doctors)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (patient == null)
                return NotFound(new { Message = "Patient not found." });

            return Ok(new
            {
                Patient = patient.Adapt<PatientResponse>(),
                Doctors = patient.Doctors
                    .Where(d => !d.IsDeleted)
                    .Select(d => new { d.Id, d.Name, Specialty = d.Specialty.ToString() })
            });
        }

        [HttpDelete("patients/{id:int}")]
        public async Task<IActionResult> DeletePatient(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user is not Patient patient || patient.IsDeleted)
                return NotFound(new { Message = "Patient not found." });

            patient.IsDeleted = true;
            patient.LockoutEnabled = true;
            patient.LockoutEnd = DateTimeOffset.MaxValue;

            var result = await _userManager.UpdateAsync(patient);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { Message = "Patient deleted successfully." });
        }

        [HttpPost("doctors/{doctorId:int}/patients/{patientId:int}")]
        public async Task<IActionResult> AssignPatientToDoctor(
            int doctorId, int patientId)
        {
            var doctor = await _context.Doctors
                .Include(d => d.Patients)
                .FirstOrDefaultAsync(d => d.Id == doctorId && !d.IsDeleted);

            if (doctor == null)
                return NotFound(new { Message = "Doctor not found." });

            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted);

            if (patient == null)
                return NotFound(new { Message = "Patient not found." });

            if (doctor.Patients.Any(p => p.Id == patientId))
            {
                return Conflict(new
                {
                    Message = "This patient is already assigned to this doctor."
                });
            }

            doctor.Patients.Add(patient);

            await _context.SaveChangesAsync();

            return Ok(new { Message = "Patient assigned to doctor successfully." });
        }

        [HttpDelete("doctors/{doctorId:int}/patients/{patientId:int}")]
        public async Task<IActionResult> UnassignPatientFromDoctor(
            int doctorId, int patientId)
        {
            var doctor = await _context.Doctors
                .Include(d => d.Patients)
                .FirstOrDefaultAsync(d => d.Id == doctorId && !d.IsDeleted);

            if (doctor == null)
                return NotFound(new { Message = "Doctor not found." });

            var patient = doctor.Patients.FirstOrDefault(p => p.Id == patientId);

            if (patient == null)
            {
                return NotFound(new
                {
                    Message = "This patient is not assigned to this doctor."
                });
            }

            doctor.Patients.Remove(patient);

            await _context.SaveChangesAsync();

            return Ok(new { Message = "Patient removed from doctor successfully." });
        }

        [HttpGet("doctors/{doctorId:int}/patients")]
        public async Task<IActionResult> GetDoctorPatients(int doctorId)
        {
            var doctor = await _context.Doctors
                .AsNoTracking()
                .Include(d => d.Patients)
                .FirstOrDefaultAsync(d => d.Id == doctorId && !d.IsDeleted);

            if (doctor == null)
                return NotFound(new { Message = "Doctor not found." });

            var patients = doctor.Patients
                .Where(p => !p.IsDeleted)
                .ToList();

            return Ok(new
            {
                Doctor = doctor.Adapt<DoctorResponse>(),
                Patients = patients.Adapt<List<PatientResponse>>()
            });
        }
    }
}
