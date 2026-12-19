
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class ProjectTasksController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public ProjectTasksController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var id) ? id : 0;

        private bool IsAdmin => User.IsInRole("Admin");

        private bool IsProjectOwner => User.IsInRole("ProjectOwner");

        private static readonly string[] AllowedStatuses =
        {
            "ToDo",
            "InProgress",
            "Done"
        };

        // Vérifier si l'utilisateur peut gérer un projet
        private async Task<bool> CanManageProject(int projectId)
        {
            if (IsAdmin)
            {
                return await _context.Projects
                    .AnyAsync(p => p.ProjectId == projectId);
            }

            if (!IsProjectOwner)
                return false;

            return await _context.Projects.AnyAsync(p =>
                p.ProjectId == projectId &&
                p.OwnerId == CurrentUserId);
        }

        // Tâches accessibles selon le rôle
        private IQueryable<ProjectTask> AccessibleTasks()
        {
            var query = _context.ProjectTasks
                .Include(t => t.Project)
                .Include(t => t.AssignedUser)
                .AsQueryable();

            if (IsAdmin)
                return query;

            if (IsProjectOwner)
            {
                return query.Where(t =>
                    t.Project.OwnerId == CurrentUserId);
            }

            return query.Where(t =>
                t.AssignedUserId == CurrentUserId);
        }

        // Charger les listes des formulaires
        private async Task LoadLists(
            int? selectedProjectId = null,
            int? selectedUserId = null)
        {
            var projects = _context.Projects.AsQueryable();

            if (!IsAdmin)
            {
                projects = projects.Where(p =>
                    p.OwnerId == CurrentUserId);
            }

            var projectItems = await projects
                .OrderBy(p => p.Title)
                .Select(p => new
                {
                    p.ProjectId,
                    p.Title
                })
                .ToListAsync();

            ViewBag.ProjectId = new SelectList(
                projectItems,
                "ProjectId",
                "Title",
                selectedProjectId
            );

            var users = await _context.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName
                })
                .ToListAsync();

            ViewBag.AssignedUserId = new SelectList(
                users,
                "UserId",
                "FullName",
                selectedUserId
            );
        }

        // Vérifier les références et le statut
        private async Task<bool> ReferencesAreValid(ProjectTask task)
        {
            bool projectExists = await CanManageProject(task.ProjectId);

            bool userExists = !task.AssignedUserId.HasValue ||
                await _context.Users.AnyAsync(
                    u => u.UserId == task.AssignedUserId.Value &&
                         u.IsActive);

            bool validStatus = AllowedStatuses.Contains(task.Status);

            if (!projectExists)
            {
                ModelState.AddModelError(
                    "ProjectId",
                    "Projet invalide ou vous n'avez pas accès à ce projet."
                );
            }

            if (!userExists)
            {
                ModelState.AddModelError(
                    "AssignedUserId",
                    "Veuillez choisir un utilisateur actif et valide."
                );
            }

            if (!validStatus)
            {
                ModelState.AddModelError(
                    "Status",
                    "Statut invalide."
                );
            }

            return projectExists && userExists && validStatus;
        }

        // LISTE DES TÂCHES
        public async Task<IActionResult> Index()
        {
            var tasks = await AccessibleTasks()
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(tasks);
        }

        // TABLEAU KANBAN
        public async Task<IActionResult> Kanban()
        {
            var tasks = await AccessibleTasks()
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(tasks);
        }

        // MODIFIER LE STATUT DEPUIS LE KANBAN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            if (!AllowedStatuses.Contains(status))
            {
                TempData["Error"] = "Statut invalide.";
                return RedirectToAction(nameof(Kanban));
            }

            var task = await AccessibleTasks()
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (task == null)
                return NotFound();

            // Un membre ne peut modifier que ses tâches assignées.
            // Admin et ProjectOwner peuvent modifier les tâches accessibles.
            task.Status = status;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Statut de la tâche mis à jour.";

            return RedirectToAction(nameof(Kanban));
        }

        // DETAILS D'UNE TÂCHE
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var task = await AccessibleTasks()
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (task == null)
                return NotFound();

            return View(task);
        }

        // FORMULAIRE DE CRÉATION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create()
        {
            await LoadLists();
            return View();
        }

        // CRÉER UNE TÂCHE
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(ProjectTask task)
        {
            await ReferencesAreValid(task);

            if (ModelState.IsValid)
            {
                task.CreatedAt = DateTime.UtcNow;

                _context.ProjectTasks.Add(task);

                if (task.AssignedUserId.HasValue)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = task.AssignedUserId.Value,
                        Title = "Nouvelle tâche assignée",
                        Message = $"La tâche « {task.Title} » vous a été assignée.",
                        Type = "Task",
                        CreatedAt = DateTime.UtcNow,
                        IsRead = false
                    });
                }

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Tâche créée avec succès.";

                return RedirectToAction(nameof(Index));
            }

            await LoadLists(task.ProjectId, task.AssignedUserId);
            return View(task);
        }

        // FORMULAIRE DE MODIFICATION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var task = await AccessibleTasks()
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (task == null)
                return NotFound();

            await LoadLists(task.ProjectId, task.AssignedUserId);
            return View(task);
        }

        // MODIFIER UNE TÂCHE
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(int id, ProjectTask task)
        {
            if (id != task.TaskId)
                return NotFound();

            var existingTask = await AccessibleTasks()
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (existingTask == null)
                return NotFound();

            await ReferencesAreValid(task);

            if (ModelState.IsValid)
            {
                int? previousAssignedUserId =
                    existingTask.AssignedUserId;

                existingTask.Title = task.Title;
                existingTask.Description = task.Description;
                existingTask.DueDate = task.DueDate;
                existingTask.Status = task.Status;
                existingTask.ProjectId = task.ProjectId;
                existingTask.AssignedUserId = task.AssignedUserId;

                if (task.AssignedUserId.HasValue &&
                    task.AssignedUserId != previousAssignedUserId)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = task.AssignedUserId.Value,
                        Title = "Nouvelle tâche assignée",
                        Message = $"La tâche « {task.Title} » vous a été assignée.",
                        Type = "Task",
                        CreatedAt = DateTime.UtcNow,
                        IsRead = false
                    });
                }

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Tâche modifiée avec succès.";

                return RedirectToAction(nameof(Index));
            }

            await LoadLists(task.ProjectId, task.AssignedUserId);
            return View(task);
        }

        // CONFIRMATION DE SUPPRESSION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var task = await AccessibleTasks()
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (task == null)
                return NotFound();

            return View(task);
        }

        // SUPPRIMER UNE TÂCHE
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var task = await AccessibleTasks()
                .FirstOrDefaultAsync(t => t.TaskId == id);

            if (task == null)
                return NotFound();

            _context.ProjectTasks.Remove(task);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Tâche supprimée avec succès.";

            return RedirectToAction(nameof(Index));
        }
    }
}
