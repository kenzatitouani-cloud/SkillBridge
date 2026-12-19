using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class ApplicationsController : Controller
    {
        private readonly SkillBridgeDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ApplicationsController(
            SkillBridgeDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private int? CurrentUserId
        {
            get
            {
                var id = User.FindFirstValue(ClaimTypes.NameIdentifier);

                return int.TryParse(id, out var userId)
                    ? userId
                    : null;
            }
        }

        private bool IsAdmin => User.IsInRole("Admin");

        private bool IsProjectOwner => User.IsInRole("ProjectOwner");

        private static readonly string[] AllowedStatuses =
        {
            "Pending",
            "Accepted",
            "Rejected"
        };

        private async Task LoadLists(
            int? selectedProject = null,
            int? selectedUser = null)
        {
            var projects = await _context.Projects
                .Where(p => p.Status == "Open")
                .OrderBy(p => p.Title)
                .ToListAsync();

            ViewBag.ProjectId = new SelectList(
                projects, "ProjectId", "Title", selectedProject);

            if (IsAdmin)
            {
                var users = await _context.Users
                    .Where(u => u.IsActive)
                    .OrderBy(u => u.FullName)
                    .ToListAsync();

                ViewBag.UserId = new SelectList(
                    users, "UserId", "FullName", selectedUser);
            }
        }

        private async Task<SkillBridge.Models.Application?>
            FindAccessibleApplication(int id)
        {
            var application = await _context.Applications
                .Include(a => a.Project)
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.ApplicationId == id);

            if (application == null)
                return null;

            if (IsAdmin)
                return application;

            if (application.UserId == CurrentUserId)
                return application;

            if (IsProjectOwner &&
                application.Project?.OwnerId == CurrentUserId)
                return application;

            return null;
        }

        private void ValidateStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status) ||
                !AllowedStatuses.Contains(status))
            {
                ModelState.AddModelError(
                    "Status",
                    "Statut invalide. Choisissez Pending, Accepted ou Rejected.");
            }
        }

        // GET: Applications
        public async Task<IActionResult> Index()
        {
            var query = _context.Applications
                .Include(a => a.Project)
                .Include(a => a.User)
                .AsNoTracking()
                .AsQueryable();

            if (!IsAdmin)
            {
                var userId = CurrentUserId;

                if (userId == null)
                    return Forbid();

                if (IsProjectOwner)
                {
                    query = query.Where(a =>
                        a.UserId == userId ||
                        a.Project.OwnerId == userId);
                }
                else
                {
                    query = query.Where(a => a.UserId == userId);
                }
            }

            var applications = await query
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            return View(applications);
        }

        // GET: Applications/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var application =
                await FindAccessibleApplication(id.Value);

            if (application == null)
                return NotFound();

            return View(application);
        }

        // GET: Applications/Create
        public async Task<IActionResult> Create()
        {
            if (CurrentUserId == null)
                return Forbid();

            await LoadLists();

            return View();
        }

        // POST: Applications/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ProjectId,UserId,CoverLetter")]
            SkillBridge.Models.Application application)
        {
            if (CurrentUserId == null)
                return Forbid();

            if (!IsAdmin)
            {
                application.UserId = CurrentUserId.Value;
                ModelState.Remove(nameof(application.UserId));
            }

            bool projectExists = await _context.Projects.AnyAsync(p =>
                p.ProjectId == application.ProjectId &&
                p.Status == "Open");

            bool userExists = await _context.Users.AnyAsync(u =>
                u.UserId == application.UserId &&
                u.IsActive);

            if (!projectExists)
            {
                ModelState.AddModelError(
                    "ProjectId",
                    "Projet invalide ou non disponible.");
            }

            if (!userExists)
            {
                ModelState.AddModelError(
                    "UserId",
                    "Utilisateur invalide ou inactif.");
            }

            if (projectExists && !IsAdmin)
            {
                bool isOwnProject = await _context.Projects.AnyAsync(p =>
                    p.ProjectId == application.ProjectId &&
                    p.OwnerId == CurrentUserId);

                if (isOwnProject)
                {
                    ModelState.AddModelError(
                        "ProjectId",
                        "Vous ne pouvez pas candidater à votre propre projet.");
                }
            }

            bool duplicate = await _context.Applications.AnyAsync(a =>
                a.ProjectId == application.ProjectId &&
                a.UserId == application.UserId);

            if (duplicate)
            {
                ModelState.AddModelError(
                    "ProjectId",
                    "Vous avez déjà candidaté à ce projet.");
            }

            if (!ModelState.IsValid)
            {
                await LoadLists(
                    application.ProjectId,
                    IsAdmin ? application.UserId : null);

                return View(application);
            }

            application.AppliedAt = DateTime.UtcNow;
            application.Status = "Pending";

            var projectInfo = await _context.Projects
                .Where(p => p.ProjectId == application.ProjectId)
                .Select(p => new
                {
                    p.OwnerId,
                    p.Title
                })
                .FirstOrDefaultAsync();

            _context.Applications.Add(application);

            if (projectInfo != null &&
                projectInfo.OwnerId != application.UserId)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = projectInfo.OwnerId,
                    Title = "Nouvelle candidature",
                    Message = $"Un membre vient de postuler à votre projet : {projectInfo.Title}.",
                    Type = "Application",
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Votre candidature a été envoyée avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Applications/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var application =
                await FindAccessibleApplication(id.Value);

            if (application == null)
                return NotFound();

            if (IsAdmin)
            {
                await LoadLists(
                    application.ProjectId,
                    application.UserId);
            }
            else
            {
                await LoadLists(
                    selectedProject: application.ProjectId);
            }

            return View(application);
        }

        // POST: Applications/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("ApplicationId,ProjectId,UserId,CoverLetter,Status")]
            SkillBridge.Models.Application input)
        {
            if (id != input.ApplicationId)
                return NotFound();

            var existing = await _context.Applications
                .Include(a => a.Project)
                .FirstOrDefaultAsync(a => a.ApplicationId == id);

            if (existing == null)
                return NotFound();

            if (!IsAdmin &&
                existing.UserId != CurrentUserId &&
                !(IsProjectOwner &&
                  existing.Project?.OwnerId == CurrentUserId))
            {
                return Forbid();
            }

            string oldStatus = existing.Status;

            if (!IsAdmin)
            {
                if (existing.UserId == CurrentUserId)
                {
                    existing.CoverLetter = input.CoverLetter;
                }
                else if (IsProjectOwner &&
                         existing.Project?.OwnerId == CurrentUserId)
                {
                    ValidateStatus(input.Status);

                    if (!ModelState.IsValid)
                    {
                        await LoadLists(
                            selectedProject: existing.ProjectId);

                        return View(existing);
                    }

                    existing.Status = input.Status;
                }
            }
            else
            {
                bool projectExists = await _context.Projects.AnyAsync(p =>
                    p.ProjectId == input.ProjectId);

                bool userExists = await _context.Users.AnyAsync(u =>
                    u.UserId == input.UserId && u.IsActive);

                if (!projectExists)
                    ModelState.AddModelError("ProjectId", "Projet invalide.");

                if (!userExists)
                    ModelState.AddModelError("UserId", "Utilisateur invalide.");

                ValidateStatus(input.Status);

                if (!ModelState.IsValid)
                {
                    await LoadLists(input.ProjectId, input.UserId);
                    return View(input);
                }

                bool duplicate = await _context.Applications.AnyAsync(a =>
                    a.ProjectId == input.ProjectId &&
                    a.UserId == input.UserId &&
                    a.ApplicationId != id);

                if (duplicate)
                {
                    ModelState.AddModelError(
                        "ProjectId",
                        "Cette candidature existe déjà.");

                    await LoadLists(input.ProjectId, input.UserId);
                    return View(input);
                }

                existing.ProjectId = input.ProjectId;
                existing.UserId = input.UserId;
                existing.CoverLetter = input.CoverLetter;
                existing.Status = input.Status;
            }

            if (existing.Status != oldStatus)
            {
                string title = "";
                string message = "";

                if (existing.Status == "Accepted")
                {
                    title = "Candidature acceptée";
                    message = $"Félicitations ! Votre candidature pour le projet {existing.Project?.Title} a été acceptée.";
                }
                else if (existing.Status == "Rejected")
                {
                    title = "Candidature refusée";
                    message = $"Votre candidature pour le projet {existing.Project?.Title} a été refusée.";
                }

                if (!string.IsNullOrEmpty(title))
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = existing.UserId,
                        Title = title,
                        Message = message,
                        Type = "Application",
                        CreatedAt = DateTime.UtcNow,
                        IsRead = false
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Candidature mise à jour avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Applications/DownloadCandidateCv/5
        // Téléchargement sécurisé du CV d'un candidat.
        [HttpGet]
        public async Task<IActionResult> DownloadCandidateCv(int id)
        {
            if (!IsAdmin && !IsProjectOwner)
                return Forbid();

            var application = await _context.Applications
                .Include(a => a.Project)
                .Include(a => a.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.ApplicationId == id);

            if (application == null)
                return NotFound();

            // Le chef de projet accède uniquement aux candidatures
            // de ses propres projets.
            if (!IsAdmin &&
                application.Project?.OwnerId != CurrentUserId)
            {
                return Forbid();
            }

            string? fileName = application.User?.CvFilePath;

            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName != Path.GetFileName(fileName) ||
                !fileName.EndsWith(
                    ".pdf",
                    StringComparison.OrdinalIgnoreCase))
            {
                return NotFound("CV introuvable.");
            }

            string directory = Path.GetFullPath(
                Path.Combine(
                    _environment.ContentRootPath,
                    "App_Data",
                    "PrivateUploads",
                    "cvs"));

            string fullPath = Path.GetFullPath(
                Path.Combine(directory, fileName));

            if (!fullPath.StartsWith(
                directory + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            if (!System.IO.File.Exists(fullPath))
                return NotFound("Le fichier CV n'existe plus.");

            return PhysicalFile(
                fullPath,
                "application/pdf",
                $"CV_Candidat_{application.UserId}.pdf");
        }

        // GET: Applications/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var application =
                await FindAccessibleApplication(id.Value);

            if (application == null)
                return NotFound();

            if (!IsAdmin && application.UserId != CurrentUserId)
                return Forbid();

            return View(application);
        }

        // POST: Applications/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var application = await _context.Applications
                .FirstOrDefaultAsync(a => a.ApplicationId == id);

            if (application == null)
                return NotFound();

            if (!IsAdmin && application.UserId != CurrentUserId)
                return Forbid();

            _context.Applications.Remove(application);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Candidature supprimée avec succès.";

            return RedirectToAction(nameof(Index));
        }
    }
}



