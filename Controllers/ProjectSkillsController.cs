
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillBridge.Data;
using SkillBridge.Models;
using System.Security.Claims;

namespace SkillBridge.Controllers
{
    [Authorize]
    public class ProjectSkillsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public ProjectSkillsController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsProjectOwner => User.IsInRole("ProjectOwner");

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

        private async Task<Project?> FindAccessibleProject(int projectId)
        {
            var query = _context.Projects
                .AsQueryable();

            if (!IsAdmin)
            {
                if (!IsProjectOwner || CurrentUserId == null)
                    return null;

                query = query.Where(p => p.OwnerId == CurrentUserId.Value);
            }

            return await query.FirstOrDefaultAsync(
                p => p.ProjectId == projectId);
        }

        private async Task LoadLists(
            int? selectedProjectId = null,
            int? selectedSkillId = null)
        {
            var projectsQuery = _context.Projects.AsQueryable();

            if (!IsAdmin)
            {
                if (CurrentUserId == null)
                {
                    projectsQuery = projectsQuery.Where(p => false);
                }
                else
                {
                    projectsQuery = projectsQuery.Where(
                        p => p.OwnerId == CurrentUserId.Value);
                }
            }

            var projects = await projectsQuery
                .OrderBy(p => p.Title)
                .ToListAsync();

            var skills = await _context.Skills
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.ProjectId = new SelectList(
                projects,
                "ProjectId",
                "Title",
                selectedProjectId);

            ViewBag.SkillId = new SelectList(
                skills,
                "SkillId",
                "Name",
                selectedSkillId);
        }

        // INDEX
        public async Task<IActionResult> Index()
        {
            var projectSkills = await _context.ProjectSkills
                .Include(ps => ps.Project)
                .Include(ps => ps.Skill)
                .AsNoTracking()
                .OrderBy(ps => ps.Project.Title)
                .ThenBy(ps => ps.Skill.Name)
                .ToListAsync();

            return View(projectSkills);
        }

        // DETAILS
        public async Task<IActionResult> Details(
            int? projectId,
            int? skillId)
        {
            if (projectId == null || skillId == null)
                return NotFound();

            var projectSkill = await _context.ProjectSkills
                .Include(ps => ps.Project)
                .Include(ps => ps.Skill)
                .AsNoTracking()
                .FirstOrDefaultAsync(ps =>
                    ps.ProjectId == projectId &&
                    ps.SkillId == skillId);

            if (projectSkill == null)
                return NotFound();

            return View(projectSkill);
        }

        // CREATE - GET
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create()
        {
            await LoadLists();
            return View();
        }

        // CREATE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(
            [Bind("ProjectId,SkillId")] ProjectSkill projectSkill)
        {
            var project = await FindAccessibleProject(projectSkill.ProjectId);

            if (project == null)
                return Forbid();

            bool skillExists = await _context.Skills
                .AnyAsync(s => s.SkillId == projectSkill.SkillId);

            if (!skillExists)
            {
                ModelState.AddModelError(
                    "SkillId",
                    "Veuillez sélectionner une compétence valide.");
            }

            bool alreadyExists = await _context.ProjectSkills
                .AnyAsync(ps =>
                    ps.ProjectId == projectSkill.ProjectId &&
                    ps.SkillId == projectSkill.SkillId);

            if (alreadyExists)
            {
                ModelState.AddModelError(
                    "",
                    "Cette compétence est déjà associée à ce projet.");
            }

            if (ModelState.IsValid)
            {
                _context.ProjectSkills.Add(projectSkill);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Compétence associée au projet avec succès.";

                return RedirectToAction(nameof(Index));
            }

            await LoadLists(projectSkill.ProjectId, projectSkill.SkillId);
            return View(projectSkill);
        }

        // EDIT - GET
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(
            int? projectId,
            int? skillId)
        {
            if (projectId == null || skillId == null)
                return NotFound();

            var project = await FindAccessibleProject(projectId.Value);

            if (project == null)
                return NotFound();

            var projectSkill = await _context.ProjectSkills
                .Include(ps => ps.Project)
                .Include(ps => ps.Skill)
                .FirstOrDefaultAsync(ps =>
                    ps.ProjectId == projectId &&
                    ps.SkillId == skillId);

            if (projectSkill == null)
                return NotFound();

            await LoadLists(projectSkill.ProjectId, projectSkill.SkillId);

            return View(projectSkill);
        }

        // EDIT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(
            int projectId,
            int skillId,
            int newSkillId)
        {
            var project = await FindAccessibleProject(projectId);

            if (project == null)
                return NotFound();

            var projectSkill = await _context.ProjectSkills
                .Include(ps => ps.Skill)
                .FirstOrDefaultAsync(ps =>
                    ps.ProjectId == projectId &&
                    ps.SkillId == skillId);

            if (projectSkill == null)
                return NotFound();

            bool skillExists = await _context.Skills
                .AnyAsync(s => s.SkillId == newSkillId);

            bool alreadyExists = await _context.ProjectSkills
                .AnyAsync(ps =>
                    ps.ProjectId == projectId &&
                    ps.SkillId == newSkillId);

            if (!skillExists)
            {
                ModelState.AddModelError(
                    "",
                    "La compétence sélectionnée est invalide.");
            }
            else if (newSkillId != skillId && alreadyExists)
            {
                ModelState.AddModelError(
                    "",
                    "Cette compétence est déjà associée à ce projet.");
            }

            if (!ModelState.IsValid)
            {
                await LoadLists(projectId, newSkillId);
                return View(projectSkill);
            }

            if (newSkillId != skillId)
            {
                _context.ProjectSkills.Remove(projectSkill);

                _context.ProjectSkills.Add(new ProjectSkill
                {
                    ProjectId = projectId,
                    SkillId = newSkillId
                });

                await _context.SaveChangesAsync();
            }

            TempData["Success"] =
                "Compétence du projet modifiée avec succès.";

            return RedirectToAction(nameof(Index));
        }

        // DELETE - GET
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Delete(
            int? projectId,
            int? skillId)
        {
            if (projectId == null || skillId == null)
                return NotFound();

            var project = await FindAccessibleProject(projectId.Value);

            if (project == null)
                return NotFound();

            var projectSkill = await _context.ProjectSkills
                .Include(ps => ps.Project)
                .Include(ps => ps.Skill)
                .AsNoTracking()
                .FirstOrDefaultAsync(ps =>
                    ps.ProjectId == projectId &&
                    ps.SkillId == skillId);

            if (projectSkill == null)
                return NotFound();

            return View(projectSkill);
        }

        // DELETE - POST
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> DeleteConfirmed(
            int projectId,
            int skillId)
        {
            var project = await FindAccessibleProject(projectId);

            if (project == null)
                return NotFound();

            var projectSkill = await _context.ProjectSkills
                .FirstOrDefaultAsync(ps =>
                    ps.ProjectId == projectId &&
                    ps.SkillId == skillId);

            if (projectSkill == null)
                return NotFound();

            _context.ProjectSkills.Remove(projectSkill);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Compétence retirée du projet avec succès.";

            return RedirectToAction(nameof(Index));
        }
    }
}
