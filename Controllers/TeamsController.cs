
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
    public class TeamsController : Controller
    {
        private readonly SkillBridgeDbContext _context;

        public TeamsController(SkillBridgeDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var id) ? id : 0;

        private bool IsAdmin => User.IsInRole("Admin");

        private bool IsProjectOwner =>
            User.IsInRole("ProjectOwner");

        private IQueryable<Team> AccessibleTeams()
        {
            var query = _context.Teams
                .Include(t => t.Project)
                .Include(t => t.TeamMembers)
                    .ThenInclude(tm => tm.User)
                .AsQueryable();

            if (IsAdmin)
                return query;

            if (IsProjectOwner)
            {
                return query.Where(t =>
                    t.Project.OwnerId == CurrentUserId);
            }

            return query.Where(t =>
                t.TeamMembers.Any(tm =>
                    tm.UserId == CurrentUserId));
        }

        private async Task<bool> CanManageProject(int projectId)
        {
            if (IsAdmin)
                return await _context.Projects
                    .AnyAsync(p => p.ProjectId == projectId);

            if (!IsProjectOwner)
                return false;

            return await _context.Projects.AnyAsync(p =>
                p.ProjectId == projectId &&
                p.OwnerId == CurrentUserId);
        }

        private async Task LoadProjects(int? selectedProjectId = null)
        {
            var projects = _context.Projects.AsQueryable();

            if (!IsAdmin)
            {
                projects = projects.Where(p =>
                    p.OwnerId == CurrentUserId);
            }

            var items = await projects
                .OrderBy(p => p.Title)
                .Select(p => new
                {
                    p.ProjectId,
                    p.Title
                })
                .ToListAsync();

            ViewBag.ProjectId = new SelectList(
                items,
                "ProjectId",
                "Title",
                selectedProjectId
            );
        }

        // LISTE DES EQUIPES
        public async Task<IActionResult> Index()
        {
            var teams = await AccessibleTeams()
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(teams);
        }

        // DETAILS D'UNE EQUIPE
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var team = await AccessibleTeams()
                .FirstOrDefaultAsync(t => t.TeamId == id);

            if (team == null)
                return NotFound();

            return View(team);
        }

        // FORMULAIRE DE CREATION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create()
        {
            await LoadProjects();
            return View();
        }

        // ENREGISTRER UNE NOUVELLE EQUIPE
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Create(Team team)
        {
            if (!await CanManageProject(team.ProjectId))
            {
                ModelState.AddModelError(
                    "ProjectId",
                    "Vous ne pouvez pas crÃ©er une Ã©quipe pour ce projet."
                );
            }

            if (ModelState.IsValid)
            {
                var newTeam = new Team
                {
                    Name = team.Name,
                    Description = team.Description,
                    ProjectId = team.ProjectId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Teams.Add(newTeam);
                await _context.SaveChangesAsync();

                TempData["Success"] = "L'Ã©quipe a Ã©tÃ© crÃ©Ã©e avec succÃ¨s.";

                return RedirectToAction(nameof(Index));
            }

            await LoadProjects(team.ProjectId);
            return View(team);
        }

        // FORMULAIRE DE MODIFICATION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var team = await AccessibleTeams()
                .FirstOrDefaultAsync(t => t.TeamId == id);

            if (team == null)
                return NotFound();

            await LoadProjects(team.ProjectId);
            return View(team);
        }

        // ENREGISTRER LES MODIFICATIONS
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Edit(int id, Team team)
        {
            if (id != team.TeamId)
                return NotFound();

            var existingTeam = await AccessibleTeams()
                .FirstOrDefaultAsync(t => t.TeamId == id);

            if (existingTeam == null)
                return NotFound();

            if (!await CanManageProject(team.ProjectId))
            {
                ModelState.AddModelError(
                    "ProjectId",
                    "Vous ne pouvez pas associer cette Ã©quipe Ã  ce projet."
                );
            }

            if (ModelState.IsValid)
            {
                existingTeam.Name = team.Name;
                existingTeam.Description = team.Description;
                existingTeam.ProjectId = team.ProjectId;

                await _context.SaveChangesAsync();

                TempData["Success"] = "L'Ã©quipe a Ã©tÃ© modifiÃ©e avec succÃ¨s.";

                return RedirectToAction(nameof(Index));
            }

            await LoadProjects(team.ProjectId);
            return View(team);
        }

        // CONFIRMATION DE SUPPRESSION
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var team = await AccessibleTeams()
                .FirstOrDefaultAsync(t => t.TeamId == id);

            if (team == null)
                return NotFound();

            return View(team);
        }

        // SUPPRESSION
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ProjectOwner")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var team = await AccessibleTeams()
                .FirstOrDefaultAsync(t => t.TeamId == id);

            if (team == null)
                return NotFound();

            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();

            TempData["Success"] = "L'Ã©quipe a Ã©tÃ© supprimÃ©e.";

            return RedirectToAction(nameof(Index));
        }
    }
}

