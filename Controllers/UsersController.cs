
using System;
using System.IO;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class UsersController : Controller
    {
        private readonly SkillBridgeDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IWebHostEnvironment _environment;

        public UsersController(
            SkillBridgeDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
            _passwordHasher = new PasswordHasher<User>();
        }

        private int CurrentUserId =>
            int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId) ? userId : 0;

        private bool IsAdmin => User.IsInRole("Admin");

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .AsNoTracking()
                .ToListAsync();

            return View(users);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("FullName,Email,Bio,Education")] User user,
            string password)
        {
            ModelState.Remove(nameof(SkillBridge.Models.User.PasswordHash));
            ModelState.Remove(nameof(SkillBridge.Models.User.Role));

            user.Role = "Member";
            user.IsActive = true;

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    "Password",
                    "Le mot de passe est obligatoire.");
            }

            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == user.Email);

            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "Cette adresse email existe déjà.");
            }

            if (!ModelState.IsValid)
                return View(user);

            user.PasswordHash =
                _passwordHasher.HashPassword(user, password);

            user.CreatedAt = DateTime.UtcNow;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Utilisateur créé avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // Accéder à son propre profil
        [HttpGet]
        public IActionResult MyProfile()
        {
            if (CurrentUserId <= 0)
                return Challenge();

            return RedirectToAction(
                nameof(Edit),
                new { id = CurrentUserId });
        }

        // GET : modifier un profil
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            if (!IsAdmin && id.Value != CurrentUserId)
                return Forbid();

            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        // POST : enregistrer le profil et les fichiers
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("UserId,FullName,Email,Bio,Education,Location,Experience,Specialty,PortfolioUrl,Availability,RateType,DesiredRate")]
            User input,
            IFormFile? profilePicture,
            IFormFile? cvFile)
        {
            if (id != input.UserId)
                return NotFound();

            if (!IsAdmin && id != CurrentUserId)
                return Forbid();

            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound();

            ModelState.Remove(nameof(SkillBridge.Models.User.PasswordHash));
            ModelState.Remove(nameof(SkillBridge.Models.User.Role));

            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == input.Email && u.UserId != id);

            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "Cette adresse email est déjà utilisée.");
            }

            if (profilePicture != null && profilePicture.Length > 0)
            {
                string? imageError = await ValidateImageAsync(profilePicture);

                if (imageError != null)
                    ModelState.AddModelError("profilePicture", imageError);
            }

            if (cvFile != null && cvFile.Length > 0)
            {
                string? cvError = await ValidateCvAsync(cvFile);

                if (cvError != null)
                    ModelState.AddModelError("cvFile", cvError);
            }

            if (!ModelState.IsValid)
            {
                CopyProfileFields(input, user);
                return View(user);
            }

            string? newPicturePath = null;
            string? newCvPath = null;

            string? oldPicture = user.ProfilePictureUrl;
            string? oldCv = user.CvFilePath;

            try
            {
                if (profilePicture != null && profilePicture.Length > 0)
                {
                    newPicturePath =
                        await SaveUploadAsync(profilePicture, "profiles");
                }

                if (cvFile != null && cvFile.Length > 0)
                {
                    newCvPath = await SaveCvUploadAsync(cvFile);
                }

                CopyProfileFields(input, user);

                if (newPicturePath != null)
                    user.ProfilePictureUrl = newPicturePath;

                if (newCvPath != null)
                    user.CvFilePath = newCvPath;

                await _context.SaveChangesAsync();

                if (newPicturePath != null)
                    DeleteStoredFile(oldPicture);

                if (newCvPath != null)
                    DeleteCvFile(oldCv);
            }
            catch
            {
                if (newPicturePath != null)
                    DeleteStoredFile(newPicturePath);

                if (newCvPath != null)
                    DeleteCvFile(newCvPath);

                throw;
            }

            TempData["Success"] = "Profil modifié avec succès.";

            if (IsAdmin)
                return RedirectToAction(nameof(Index));

            return RedirectToAction("Index", "Home");
        }

        // Copier uniquement les informations modifiables du profil
        private static void CopyProfileFields(User input, User user)
        {
            user.FullName = input.FullName;
            user.Email = input.Email;
            user.Bio = input.Bio;
            user.Education = input.Education;
            user.Location = input.Location;

            user.Experience = input.Experience;
            user.Specialty = input.Specialty;
            user.PortfolioUrl = input.PortfolioUrl;
            user.Availability = input.Availability;
            user.RateType = input.RateType;
            user.DesiredRate = input.DesiredRate;
        }

        // Télécharger le CV : propriétaire ou administrateur uniquement
        [HttpGet]
        public async Task<IActionResult> DownloadCv(int id)
        {
            if (!IsAdmin && id != CurrentUserId)
                return Forbid();

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null || string.IsNullOrWhiteSpace(user.CvFilePath))
                return NotFound();

            string? fullPath = GetSafeCvPath(user.CvFilePath);

            if (fullPath == null || !System.IO.File.Exists(fullPath))
                return NotFound();

            return PhysicalFile(
                fullPath,
                "application/pdf",
                "CV.pdf");
        }

        private async Task<string?> ValidateImageAsync(IFormFile file)
        {
            if (file.Length > 5 * 1024 * 1024)
                return "La photo ne doit pas dépasser 5 Mo.";

            string extension =
                (Path.GetExtension(file.FileName) ?? string.Empty).ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png" &&
                extension != ".webp")
            {
                return "Formats acceptés : JPG, JPEG, PNG et WEBP.";
            }

            byte[] header = new byte[12];

            using var stream = file.OpenReadStream();

            int read = await stream.ReadAsync(header, 0, header.Length);

            bool valid =
                (read >= 3 && header[0] == 0xFF &&
                 header[1] == 0xD8 && header[2] == 0xFF) ||
                (read >= 8 && header[0] == 0x89 &&
                 header[1] == 0x50 && header[2] == 0x4E &&
                 header[3] == 0x47) ||
                (read >= 12 && header[0] == 0x52 &&
                 header[1] == 0x49 && header[2] == 0x46 &&
                 header[8] == 0x57 && header[9] == 0x45 &&
                 header[10] == 0x42 && header[11] == 0x50);

            return valid
                ? null
                : "Le fichier sélectionné n'est pas une image valide.";
        }

        private async Task<string?> ValidateCvAsync(IFormFile file)
        {
            if (file.Length > 10 * 1024 * 1024)
                return "Le CV ne doit pas dépasser 10 Mo.";

            string extension =
                (Path.GetExtension(file.FileName) ?? string.Empty).ToLowerInvariant();

            if (extension != ".pdf")
                return "Le CV doit être au format PDF.";

            byte[] header = new byte[5];

            using var stream = file.OpenReadStream();

            int read = await stream.ReadAsync(header, 0, header.Length);

            bool valid =
                read == 5 &&
                header[0] == 0x25 &&
                header[1] == 0x50 &&
                header[2] == 0x44 &&
                header[3] == 0x46 &&
                header[4] == 0x2D;

            return valid
                ? null
                : "Le fichier sélectionné n'est pas un PDF valide.";
        }

        // Enregistrer une photo dans wwwroot
        private async Task<string> SaveUploadAsync(
            IFormFile file,
            string folder)
        {
            string extension =
                (Path.GetExtension(file.FileName) ?? string.Empty).ToLowerInvariant();

            string fileName = Guid.NewGuid().ToString("N") + extension;

            string relativePath = Path.Combine(
                "uploads",
                folder,
                fileName).Replace("\\", "/");

            string root = _environment.WebRootPath ??
                Path.Combine(_environment.ContentRootPath, "wwwroot");

            string directory = Path.Combine(root, "uploads", folder);

            Directory.CreateDirectory(directory);

            string fullPath = Path.Combine(directory, fileName);

            using var stream = new FileStream(fullPath, FileMode.Create);

            await file.CopyToAsync(stream);

            return "/" + relativePath;
        }

        // Enregistrer un CV hors de wwwroot
        private async Task<string> SaveCvUploadAsync(IFormFile file)
        {
            string fileName = Guid.NewGuid().ToString("N") + ".pdf";

            string directory = Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "PrivateUploads",
                "cvs");

            Directory.CreateDirectory(directory);

            string fullPath = Path.Combine(directory, fileName);

            using var stream = new FileStream(fullPath, FileMode.Create);

            await file.CopyToAsync(stream);

            return fileName;
        }

        // Vérifier le chemin privé du CV
        private string? GetSafeCvPath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName != Path.GetFileName(fileName) ||
                !fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string directory = Path.GetFullPath(
                Path.Combine(
                    _environment.ContentRootPath,
                    "App_Data",
                    "PrivateUploads",
                    "cvs"));

            string candidate = Path.GetFullPath(
                Path.Combine(directory, fileName));

            if (!candidate.StartsWith(
                directory + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return candidate;
        }

        private void DeleteCvFile(string? fileName)
        {
            string? path = GetSafeCvPath(fileName);

            if (path != null && System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        // Vérifier le chemin d'une photo
        private string? GetSafeStoredPath(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            string root = Path.GetFullPath(
                _environment.WebRootPath ??
                Path.Combine(_environment.ContentRootPath, "wwwroot"));

            string candidate = Path.GetFullPath(
                Path.Combine(
                    root,
                    relativePath.TrimStart('/', '\\')
                        .Replace('/', Path.DirectorySeparatorChar)));

            if (!candidate.StartsWith(
                root + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return candidate;
        }

        private void DeleteStoredFile(string? relativePath)
        {
            string? path = GetSafeStoredPath(relativePath);

            if (path != null && System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound();

            try
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                DeleteStoredFile(user.ProfilePictureUrl);
                DeleteCvFile(user.CvFilePath);

                TempData["Success"] = "Utilisateur supprimé avec succès.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Impossible de supprimer cet utilisateur : il possède encore des données associées.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

