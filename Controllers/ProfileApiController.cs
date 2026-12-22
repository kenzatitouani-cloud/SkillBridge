using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.DTOs;

namespace SkillBridge.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ProfileApiController : ControllerBase
    {
        private readonly SkillBridgeDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileApiController(
            SkillBridgeDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private int CurrentUserId =>
            int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId) ? userId : 0;

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            int userId = CurrentUserId;

            if (userId <= 0)
                return Unauthorized(new { message = "Utilisateur non authentifié." });

            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.UserSkills)
                    .ThenInclude(us => us.Skill)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return NotFound(new { message = "Profil introuvable." });

            var profile = new ProfileDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                Bio = user.Bio,
                Education = user.Education,
                Location = user.Location,
                ProfilePictureUrl = user.ProfilePictureUrl,
                HasCv = !string.IsNullOrWhiteSpace(user.CvFilePath),
                Experience = user.Experience,
                Specialty = user.Specialty,
                PortfolioUrl = user.PortfolioUrl,
                Availability = user.Availability,
                RateType = user.RateType,
                DesiredRate = user.DesiredRate,
                CreatedAt = user.CreatedAt,
                Skills = user.UserSkills
                    .Where(us => us.Skill != null)
                    .Select(us => new ProfileSkillDto
                    {
                        SkillId = us.SkillId,
                        Name = us.Skill.Name,
                        Category = us.Skill.Category,
                        Level = us.Level
                    })
                    .ToList()
            };

            return Ok(profile);
        }

        [HttpPut("me")]
        public async Task<IActionResult> UpdateMyProfile(
            [FromBody] ProfileUpdateDto input)
        {
            int userId = CurrentUserId;

            if (userId <= 0)
                return Unauthorized(new { message = "Utilisateur non authentifié." });

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return NotFound(new { message = "Profil introuvable." });

            string email = input.Email.Trim().ToLowerInvariant();

            bool emailExists = await _context.Users.AnyAsync(u =>
                u.UserId != userId && u.Email.ToLower() == email);

            if (emailExists)
                return Conflict(new { message = "Cette adresse email est déjà utilisée." });

            user.FullName = input.FullName.Trim();
            user.Email = email;
            user.Bio = Clean(input.Bio);
            user.Education = Clean(input.Education);
            user.Location = Clean(input.Location);
            user.Experience = Clean(input.Experience);
            user.Specialty = Clean(input.Specialty);
            user.PortfolioUrl = Clean(input.PortfolioUrl);
            user.Availability = Clean(input.Availability);
            user.RateType = Clean(input.RateType);
            user.DesiredRate = input.DesiredRate;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Profil modifié avec succès." });
        }

        // POST: api/users/me/photo
        [HttpPost("me/photo")]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<IActionResult> UploadProfilePhoto(
            [FromForm] IFormFile? file)
        {
            int userId = CurrentUserId;

            if (userId <= 0)
                return Unauthorized();

            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Sélectionne une photo." });

            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "La photo ne doit pas dépasser 5 Mo." });

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (extension != ".jpg" && extension != ".jpeg" &&
                extension != ".png" && extension != ".webp")
                return BadRequest(new { message = "Formats acceptés : JPG, JPEG, PNG et WEBP." });

            string? contentType = await ValidateImageAsync(file);

            if (contentType == null)
                return BadRequest(new { message = "Le fichier sélectionné n'est pas une image valide." });

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound(new { message = "Profil introuvable." });

            string root = _environment.WebRootPath ??
                Path.Combine(_environment.ContentRootPath, "wwwroot");

            string directory = Path.Combine(root, "uploads", "profiles");
            Directory.CreateDirectory(directory);

            string fileName = Guid.NewGuid().ToString("N") + extension;
            string fullPath = Path.Combine(directory, fileName);
            string relativePath = "/uploads/profiles/" + fileName;

            try
            {
                await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
                {
                    await file.CopyToAsync(stream);
                }

                string? oldPhoto = user.ProfilePictureUrl;
                user.ProfilePictureUrl = relativePath;

                await _context.SaveChangesAsync();

                DeleteOldPhoto(oldPhoto, root);

                return Ok(new
                {
                    message = "Photo de profil mise à jour.",
                    profilePictureUrl = relativePath
                });
            }
            catch
            {
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);

                throw;
            }
        }

        // POST: api/users/me/cv
        [HttpPost("me/cv")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<IActionResult> UploadCv(
            [FromForm] IFormFile? file)
        {
            int userId = CurrentUserId;

            if (userId <= 0)
                return Unauthorized();

            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Sélectionne un CV PDF." });

            if (file.Length > 10 * 1024 * 1024)
                return BadRequest(new { message = "Le CV ne doit pas dépasser 10 Mo." });

            if (!Path.GetExtension(file.FileName).Equals(
                ".pdf", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { message = "Le CV doit être au format PDF." });

            if (!await ValidatePdfAsync(file))
                return BadRequest(new { message = "Le fichier sélectionné n'est pas un PDF valide." });

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound(new { message = "Profil introuvable." });

            string directory = Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "PrivateUploads",
                "cvs");

            Directory.CreateDirectory(directory);

            string fileName = Guid.NewGuid().ToString("N") + ".pdf";
            string fullPath = Path.Combine(directory, fileName);

            try
            {
                await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
                {
                    await file.CopyToAsync(stream);
                }

                string? oldCv = user.CvFilePath;
                user.CvFilePath = fileName;

                await _context.SaveChangesAsync();

                DeleteOldCv(oldCv, directory);

                return Ok(new
                {
                    message = "CV envoyé avec succès.",
                    hasCv = true
                });
            }
            catch
            {
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);

                throw;
            }
        }

        // GET: api/users/me/cv
        [HttpGet("me/cv")]
        public async Task<IActionResult> DownloadMyCv()
        {
            int userId = CurrentUserId;

            if (userId <= 0)
                return Unauthorized();

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return NotFound(new { message = "Profil introuvable." });

            if (string.IsNullOrWhiteSpace(user.CvFilePath))
                return NotFound(new { message = "Aucun CV n'est enregistré." });

            string directory = Path.GetFullPath(Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "PrivateUploads",
                "cvs"));

            string? safePath = GetSafeCvPath(user.CvFilePath, directory);

            if (safePath == null || !System.IO.File.Exists(safePath))
                return NotFound(new { message = "Fichier CV introuvable." });

            return PhysicalFile(
                safePath,
                "application/pdf",
                "CV.pdf");
        }

        private static string? Clean(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static async Task<string?> ValidateImageAsync(IFormFile file)
        {
            byte[] header = new byte[12];

            await using var stream = file.OpenReadStream();
            int read = await stream.ReadAsync(header, 0, header.Length);

            if (read >= 3 && header[0] == 0xFF &&
                header[1] == 0xD8 && header[2] == 0xFF)
                return "image/jpeg";

            if (read >= 8 && header[0] == 0x89 &&
                header[1] == 0x50 && header[2] == 0x4E &&
                header[3] == 0x47)
                return "image/png";

            if (read >= 12 && header[0] == 0x52 &&
                header[1] == 0x49 && header[2] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 &&
                header[10] == 0x42 && header[11] == 0x50)
                return "image/webp";

            return null;
        }

        private static async Task<bool> ValidatePdfAsync(IFormFile file)
        {
            byte[] header = new byte[5];

            await using var stream = file.OpenReadStream();
            int read = await stream.ReadAsync(header, 0, header.Length);

            return read == 5 &&
                header[0] == 0x25 &&
                header[1] == 0x50 &&
                header[2] == 0x44 &&
                header[3] == 0x46 &&
                header[4] == 0x2D;
        }

        private static string? GetSafeCvPath(string fileName, string directory)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName != Path.GetFileName(fileName) ||
                !fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                return null;

            string candidate = Path.GetFullPath(Path.Combine(directory, fileName));
            string prefix = directory.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? candidate
                : null;
        }

        private static void DeleteOldCv(string? fileName, string directory)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return;

            string? path = GetSafeCvPath(fileName, directory);

            if (path != null && System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        private static void DeleteOldPhoto(string? relativePath, string root)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return;

            string normalized = relativePath.TrimStart('/', '\\')
                .Replace('/', Path.DirectorySeparatorChar);

            string directory = Path.GetFullPath(
                Path.Combine(root, "uploads", "profiles"));

            string candidate = Path.GetFullPath(Path.Combine(root, normalized));
            string prefix = directory.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            if (candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                System.IO.File.Exists(candidate))
            {
                System.IO.File.Delete(candidate);
            }
        }
    }
}
