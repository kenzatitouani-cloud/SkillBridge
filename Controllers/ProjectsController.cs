
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class ProjectsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public ProjectsController(SkillBridgeDbContext context)
        {
            _context = context;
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

        private async Task LoadOwners(int? selectedOwner = null)
        {
            var users = await _context.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewBag.OwnerId = new SelectList(
                users,
                "UserId",
                "FullName",
                selectedOwner
            );
        }

        private async Task<Project?> FindAccessibleProject(int id)
        {
            var query = _context.Projects
                .Include(p => p.Owner)
                .AsQueryable();

            if (!IsAdmin)
            {
                var userId = CurrentUserId;

                if (userId == null)
                    return null;

                query = query.Where(p => p.OwnerId == userId);
            }

            return await query.FirstOrDefaultAsync(
                p => p.ProjectId == id
            );
        }

        // Validation commune des dates
        private void ValidateProjectDates(Project project)
        {
            if (project.StartDate.HasValue &&
                project.EndDate.HasValue &&
                project.StartDate.Value.Date > project.EndDate.Value.Date)
            {
                ModelState.AddModelError(
                    "EndDate",
                    "La date de fin doit être postérieure ou égale à la date de début.");
            }

            if (project.StartDate.HasValue &&
                project.Deadline.HasValue &&
                project.Deadline.Value.Date < project.StartDate.Value.Date)
            {
                ModelState.AddModelError(
                    "Deadline",
                    "La date limite ne peut pas être antérieure à la date de début.");
            }
        }

        // GET: Projects
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            int? skillId,
            string? sortOrder)
        {
            var query = _context.Projects
                .Include(p => p.Owner)
                .Include(p => p.ProjectSkills)
                    .ThenInclude(ps => ps.Skill)
                .AsNoTracking()
                .AsQueryable();

            if (!IsAdmin && !User.IsInRole("Member"))
            {
                var userId = CurrentUserId;

                if (userId == null)
                    return Forbid();

                query = query.Where(p => p.OwnerId == userId);
            }

            ViewBag.Statuses = await query
                .Where(p => p.Status != null && p.Status != "")
                .Select(p => p.Status)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync();

            ViewBag.Skills = await _context.Skills
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();

                query = query.Where(p =>
                    p.Title.Contains(term) ||
                    p.Description.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(p => p.Status == status);
            }

            if (skillId.HasValue)
            {
                query = query.Where(p =>
                    p.ProjectSkills.Any(ps => ps.SkillId == skillId.Value));
            }

            query = sortOrder switch
            {
                "title" => query.OrderBy(p => p.Title),

                "title_desc" => query.OrderByDescending(p => p.Title),

                "deadline" => query
                    .OrderBy(p => p.Deadline == null)
                    .ThenBy(p => p.Deadline),

                "deadline_desc" => query
                    .OrderBy(p => p.Deadline == null)
                    .ThenByDescending(p => p.Deadline),

                "oldest" => query.OrderBy(p => p.CreatedAt),

                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            var projects = await query.ToListAsync();

            ViewBag.Search = search;
            ViewBag.SelectedStatus = status;
            ViewBag.SelectedSkillId = skillId;
            ViewBag.SortOrder = sortOrder;

            return View(projects);
        }

        // GET: Projects/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var project = await _context.Projects
                .Include(p => p.Owner)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            return View(project);
        }

        // GET: Projects/Create
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create()
        {
            if (IsAdmin)
                await LoadOwners();

            return View();
        }

        // POST: Projects/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(
            [Bind("Title,Description,Deadline,Status,OwnerId,StartDate,EndDate,Objectives,Deliverables,EstimatedBudget,AgreedFees,PaymentTerms")]
            Project project)
        {
            ValidateProjectDates(project);

            if (IsAdmin)
            {
                bool ownerExists = await _context.Users
                    .AnyAsync(u =>
                        u.UserId == project.OwnerId &&
                        u.IsActive);

                if (!ownerExists)
                {
                    ModelState.AddModelError(
                        "OwnerId",
                        "Veuillez sélectionner un propriétaire valide.");
                }
            }
            else
            {
                if (CurrentUserId == null)
                    return Forbid();

                project.OwnerId = CurrentUserId.Value;
            }

            if (!ModelState.IsValid)
            {
                if (IsAdmin)
                    await LoadOwners(project.OwnerId);

                return View(project);
            }

            project.CreatedAt = DateTime.UtcNow;

            _context.Projects.Add(project);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Projet créé avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Projects/Edit/5
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var project = await FindAccessibleProject(id.Value);

            if (project == null)
                return NotFound();

            if (IsAdmin)
                await LoadOwners(project.OwnerId);

            return View(project);
        }

        // POST: Projects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("ProjectId,Title,Description,Deadline,Status,OwnerId,StartDate,EndDate,Objectives,Deliverables,EstimatedBudget,AgreedFees,PaymentTerms")]
            Project input)
        {
            if (id != input.ProjectId)
                return NotFound();

            var project = await FindAccessibleProject(id);

            if (project == null)
                return NotFound();

            ValidateProjectDates(input);

            if (IsAdmin)
            {
                bool ownerExists = await _context.Users
                    .AnyAsync(u =>
                        u.UserId == input.OwnerId &&
                        u.IsActive);

                if (!ownerExists)
                {
                    ModelState.AddModelError(
                        "OwnerId",
                        "Veuillez sélectionner un propriétaire valide.");
                }
            }

            if (!ModelState.IsValid)
            {
                if (IsAdmin)
                    await LoadOwners(input.OwnerId);

                return View(input);
            }

            // Informations générales
            project.Title = input.Title;
            project.Description = input.Description;
            project.Status = input.Status;
            project.Deadline = input.Deadline;

            // Planification
            project.StartDate = input.StartDate;
            project.EndDate = input.EndDate;

            // Organisation
            project.Objectives = input.Objectives;
            project.Deliverables = input.Deliverables;

            // Informations financières
            project.EstimatedBudget = input.EstimatedBudget;
            project.AgreedFees = input.AgreedFees;
            project.PaymentTerms = input.PaymentTerms;

            // Seul l'administrateur peut changer le propriétaire
            if (IsAdmin)
                project.OwnerId = input.OwnerId;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Projet modifié avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Projects/Delete/5
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var project = await FindAccessibleProject(id.Value);

            if (project == null)
                return NotFound();

            return View(project);
        }

        // POST: Projects/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var project = await FindAccessibleProject(id);

            if (project == null)
                return NotFound();

            _context.Projects.Remove(project);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Success"] = "Projet supprimé avec succès.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Impossible de supprimer ce projet car il est encore utilisé par des candidatures, des équipes, des tâches ou des compétences.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
